// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Application;
using Sphere10.Framework.Web.Notion.V3;

namespace Sphere10.Framework.Web.Notion.Tests.V3;

/// <summary>
/// <see cref="NotionRetryPolicy"/> repeats the calls of the private API, which are POSTs that only read, and waits out Notion's rate
/// limit instead of backing off from a short delay.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class NotionRetryPolicyTests {

	/// <summary>A POST is repeated after a fault that the Framework's policy repeats only for safe methods, and after a timeout reply.</summary>
	[TestCase(HttpStatusCode.TooManyRequests)]
	[TestCase(HttpStatusCode.RequestTimeout)]
	[TestCase(HttpStatusCode.InternalServerError)]
	[TestCase(HttpStatusCode.BadGateway)]
	[TestCase(HttpStatusCode.ServiceUnavailable)]
	[TestCase(HttpStatusCode.GatewayTimeout)]
	public void APostIsRepeatedAfterAFaultOfTheServer(HttpStatusCode status) {
		using var request = new HttpRequestMessage(HttpMethod.Post, "https://notion.test/api/v3/loadPageChunk") { Content = new StringContent("{}") };
		using var response = new HttpResponseMessage(status);
		Assert.That(new NotionRetryPolicy().ShouldRetry(request, response, 0), Is.True);
	}

	/// <summary>A refusal of the request itself is not repeated, and neither is anything after the last repetition.</summary>
	[Test]
	public void ARefusalAndTheLastAttemptAreNotRepeated() {
		using var request = new HttpRequestMessage(HttpMethod.Post, "https://notion.test/api/v3/loadPageChunk") { Content = new StringContent("{}") };
		using var refused = new HttpResponseMessage(HttpStatusCode.BadRequest);
		using var limited = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
		using var timedOut = new HttpResponseMessage(HttpStatusCode.RequestTimeout);
		var policy = new NotionRetryPolicy(maxRetries: 2);
		Assert.That(policy.ShouldRetry(request, refused, 0), Is.False);
		Assert.That(policy.ShouldRetry(request, limited, 1), Is.True);
		Assert.That(policy.ShouldRetry(request, limited, 2), Is.False);
		Assert.That(policy.ShouldRetry(request, timedOut, 2), Is.False);
	}

	/// <summary>A broken connection is repeated too, since the call only read.</summary>
	[Test]
	public void APostIsRepeatedAfterANetworkError() {
		using var request = new HttpRequestMessage(HttpMethod.Post, "https://notion.test/api/v3/loadPageChunk") { Content = new StringContent("{}") };
		Assert.That(new NotionRetryPolicy().ShouldRetry(request, new HttpRequestException("Connection reset"), 0), Is.True);
		Assert.That(new RestRetryPolicy().ShouldRetry(request, new HttpRequestException("Connection reset"), 0), Is.False, "The Framework's policy does not repeat a POST");
	}

	/// <summary>A rate limit that names no wait is waited out for Notion's cooldown and a random part of up to a quarter of it.</summary>
	[Test]
	[Repeat(20)]
	public void ARateLimitWithoutAWaitIsWaitedOutForTheCooldown() {
		using var request = new HttpRequestMessage(HttpMethod.Post, "https://notion.test/api/v3/loadPageChunk");
		using var limited = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
		var delay = new NotionRetryPolicy(rateLimitCooldown: TimeSpan.FromSeconds(40)).GetDelay(request, limited, 0);
		Assert.That(delay, Is.InRange(TimeSpan.FromSeconds(40), TimeSpan.FromSeconds(50)));
	}

	/// <summary>A wait Notion names is used as it is, up to two minutes.</summary>
	[TestCase(7, 7)]
	[TestCase(120, 120)]
	[TestCase(600, 120)]
	public void ARateLimitThatNamesAWaitIsWaitedOutForIt(int retryAfterSeconds, int expectedSeconds) {
		using var request = new HttpRequestMessage(HttpMethod.Post, "https://notion.test/api/v3/loadPageChunk");
		using var limited = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
		limited.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(retryAfterSeconds));
		Assert.That(new NotionRetryPolicy().GetDelay(request, limited, 0), Is.EqualTo(TimeSpan.FromSeconds(expectedSeconds)));
	}

	/// <summary>A fault other than a rate limit backs off from a second, as the Framework's policy does.</summary>
	[Test]
	public void AServerFaultBacksOffFromASecond() {
		using var request = new HttpRequestMessage(HttpMethod.Post, "https://notion.test/api/v3/loadPageChunk");
		using var fault = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
		Assert.That(new NotionRetryPolicy().GetDelay(request, fault, 0), Is.InRange(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)));
	}

	/// <summary>Through the transport, a call that was rate limited is sent again and returns the reply that followed.</summary>
	[Test]
	public async Task ARateLimitedCallIsSentAgain() {
		// Notion limits the first attempt and answers the second.
		var policy = new NotionRetryPolicy(maxRetries: 2, rateLimitCooldown: TimeSpan.FromMilliseconds(1));
		using var transport = new ScriptedNotionRestClient(retryPolicy: policy)
			.Answer("""{ "errorId": "e1", "name": "RateLimited", "message": "Slow down." }""", HttpStatusCode.TooManyRequests)
			.Answer("""{ "recordMap": { "block": { "b1": { "value": { "id": "b1", "version": 3 } } } } }""");
		using var client = new NotionClient(transport);
		var records = await client.GetBlocksAsync(["b1"]);

		// The same body went out twice, and the caller got the second reply.
		Assert.That(transport.Requests, Has.Length.EqualTo(2));
		Assert.That(transport.Requests[1].Body, Is.EqualTo(transport.Requests[0].Body));
		Assert.That(records.RecordMap.GetBlock("b1").Version, Is.EqualTo(3));
	}

	/// <summary>When every repetition is used up the caller gets Notion's last error.</summary>
	[Test]
	public async Task ACallThatStaysRateLimitedFailsWithNotionsError() {
		var policy = new NotionRetryPolicy(maxRetries: 2, rateLimitCooldown: TimeSpan.FromMilliseconds(1));
		using var transport = new ScriptedNotionRestClient(retryPolicy: policy).Answer("""{ "errorId": "e1", "name": "RateLimited", "message": "Slow down." }""", HttpStatusCode.TooManyRequests);
		using var client = new NotionClient(transport);
		await Assert.ThatAsync(
			() => client.GetBlocksAsync(["b1"]),
			Throws.TypeOf<NotionApiException>().With.Property(nameof(NotionApiException.StatusCode)).EqualTo(HttpStatusCode.TooManyRequests)
		);
		Assert.That(transport.Requests, Has.Length.EqualTo(3));
	}
}
