// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// <see cref="RestClient"/> sends a failed request again only as its <see cref="IRestRetryPolicy"/> decides. The cases follow the
/// retry tests of the Notion SDK for .NET, whose policy <see cref="RestRetryPolicy"/> generalises.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class RestClientRetryTests {

	/// <summary>A rate-limited request was not processed, so it is repeated whatever its method.</summary>
	[TestCase("GET")]
	[TestCase("POST")]
	[TestCase("PATCH")]
	public async Task RateLimitedRequestIsRepeatedWhateverItsMethod(string method) {
		// The server refuses once with 429 and then answers.
		using var client = CreateClient(FastPolicy(1), ScriptedRestClient.Answer((HttpStatusCode)429), ScriptedRestClient.Answer(HttpStatusCode.OK, """{"name":"ok"}"""));
		var reply = await SendAsync(client, method);

		// The second attempt's reply is the result.
		Assert.That(reply.Name, Is.EqualTo("ok"));
		Assert.That(client.Requests, Has.Length.EqualTo(2));
	}

	/// <summary>A server fault is repeated for a method that is safe to send twice.</summary>
	[TestCase(500, "GET")]
	[TestCase(502, "GET")]
	[TestCase(503, "DELETE")]
	[TestCase(504, "GET")]
	public async Task ServerFaultIsRepeatedForAnIdempotentMethod(int status, string method) {
		// The server fails once and then answers.
		using var client = CreateClient(FastPolicy(1), ScriptedRestClient.Answer((HttpStatusCode)status, "fault"), ScriptedRestClient.Answer(HttpStatusCode.OK, """{"name":"ok"}"""));
		var reply = await SendAsync(client, method);

		// The request was sent twice.
		Assert.That(reply.Name, Is.EqualTo("ok"));
		Assert.That(client.Requests, Has.Length.EqualTo(2));
	}

	/// <summary>A server fault is not repeated for a write, which the server may have processed.</summary>
	[TestCase(500, "POST")]
	[TestCase(503, "PATCH")]
	[TestCase(404, "GET")]
	public async Task OtherFailuresAreNotRepeated(int status, string method) {
		// The server always fails.
		using var client = CreateClient(FastPolicy(3), ScriptedRestClient.Answer((HttpStatusCode)status, "fault"));

		// The first failure ends the call.
		await Assert.ThatAsync(async () => await SendAsync(client, method), Throws.TypeOf<InvalidOperationException>());
		Assert.That(client.Requests, Has.Length.EqualTo(1));
	}

	/// <summary>The repetitions stop at the policy's limit, and the last failure is thrown.</summary>
	[Test]
	public async Task RepetitionsStopAtTheLimit() {
		// The server is always rate limiting, and the policy allows two repetitions.
		using var client = CreateClient(FastPolicy(2), ScriptedRestClient.Answer((HttpStatusCode)429, "slow down"));

		// The original and two repetitions were sent.
		await Assert.ThatAsync(async () => await SendAsync(client, "GET"), Throws.TypeOf<InvalidOperationException>().With.Message.Contains("slow down"));
		Assert.That(client.Requests, Has.Length.EqualTo(3));
	}

	/// <summary>Without a policy every request is sent once.</summary>
	[Test]
	public async Task WithoutAPolicyNothingIsRepeated() {
		// The server would answer the second attempt.
		using var client = CreateClient(null, ScriptedRestClient.Answer((HttpStatusCode)429), ScriptedRestClient.Answer(HttpStatusCode.OK, "{}"));

		// The first failure ends the call.
		await Assert.ThatAsync(async () => await SendAsync(client, "GET"), Throws.TypeOf<InvalidOperationException>());
		Assert.That(client.Requests, Has.Length.EqualTo(1));
	}

	/// <summary>A network error is repeated for a read and thrown as it is for a write.</summary>
	[TestCase("GET", 2)]
	[TestCase("POST", 1)]
	public async Task NetworkErrorIsRepeatedForAReadOnly(string method, int expectedRequests) {
		// The connection breaks once and then the server answers.
		using var client = CreateClient(FastPolicy(1), ScriptedRestClient.NetworkError(), ScriptedRestClient.Answer(HttpStatusCode.OK, """{"name":"ok"}"""));

		// A read succeeds on its repetition, a write reports the network error.
		if (expectedRequests == 2)
			Assert.That((await SendAsync(client, method)).Name, Is.EqualTo("ok"));
		else
			await Assert.ThatAsync(async () => await SendAsync(client, method), Throws.TypeOf<HttpRequestException>().With.Message.Contains("reset"));
		Assert.That(client.Requests, Has.Length.EqualTo(expectedRequests));
	}

	/// <summary>An attempt that outlasts the time limit is repeated like a network error.</summary>
	[Test]
	public async Task TimedOutReadIsRepeated() {
		// The server ignores the first attempt and answers the second. The limit applies to both, so it leaves a busy machine time to answer.
		using var client = CreateClient(FastPolicy(1), ScriptedRestClient.NoAnswer(), ScriptedRestClient.Answer(HttpStatusCode.OK, """{"name":"ok"}"""));
		client.RequestTimeout = TimeSpan.FromSeconds(1);
		var reply = await SendAsync(client, "GET");

		// The repetition's reply is the result.
		Assert.That(reply.Name, Is.EqualTo("ok"));
		Assert.That(client.Requests, Has.Length.EqualTo(2));
	}

	/// <summary>Every attempt sends the body and the prepared headers again.</summary>
	[Test]
	public async Task EachAttemptSendsTheWholeRequestAgain() {
		// A write is rate limited once.
		using var client = CreateClient(FastPolicy(1), ScriptedRestClient.Answer((HttpStatusCode)429), ScriptedRestClient.Answer(HttpStatusCode.OK, "{}"));
		await SendAsync(client, "POST");

		// Both attempts carried the same body and header.
		Assert.That(client.Requests.Select(request => request.Body), Is.All.EqualTo("""{"value":1}"""));
		Assert.That(client.Requests.Select(request => request.Headers["X-Prepared"]), Is.All.EqualTo("default"));
	}

	/// <summary>Content the caller made is read once, so its request is sent once even when the policy would repeat it.</summary>
	[Test]
	public async Task ContentGivenByTheCallerIsSentOnce() {
		// The policy repeats everything, and the body is the caller's content.
		using var client = CreateClient(new RepeatEverythingPolicy(), ScriptedRestClient.Answer((HttpStatusCode)429), ScriptedRestClient.Answer(HttpStatusCode.OK, "{}"));
		using var content = new StringContent("once");

		// The first failure ends the call.
		await Assert.ThatAsync(async () => await client.PostAsync<RestClientTests.Reply>("upload", content), Throws.TypeOf<InvalidOperationException>());
		Assert.That(client.Requests, Has.Length.EqualTo(1));
	}

	/// <summary>A policy of the caller's own is asked once per failure and decides alone.</summary>
	[Test]
	public async Task CustomPolicyDecides() {
		// The policy counts its questions and repeats twice.
		var policy = new RepeatEverythingPolicy { Limit = 2 };
		using var client = CreateClient(policy, ScriptedRestClient.Answer(HttpStatusCode.NotFound, "missing"));

		// Three attempts were made and asked about.
		await Assert.ThatAsync(async () => await SendAsync(client, "POST"), Throws.TypeOf<InvalidOperationException>());
		Assert.That(client.Requests, Has.Length.EqualTo(3));
		Assert.That(policy.Questions, Is.EqualTo(3));
	}

	/// <summary>Cancelling ends the wait between two attempts.</summary>
	[Test]
	public async Task CancellationEndsTheWaitBetweenAttempts() {
		// The policy waits a minute, and the caller gives up once that wait has begun, however long the first attempt took.
		using var cancellation = new CancellationTokenSource();
		var policy = new RepeatEverythingPolicy { Delay = TimeSpan.FromMinutes(1), WaitAsked = () => cancellation.CancelAfter(TimeSpan.FromMilliseconds(20)) };
		using var client = CreateClient(policy, ScriptedRestClient.Answer((HttpStatusCode)429));

		// The call ends as cancelled after its first attempt.
		await Assert.ThatAsync(async () => await client.GetAsync<RestClientTests.Reply>("items", cancellationToken: cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
		Assert.That(client.Requests, Has.Length.EqualTo(1));
	}

	/// <summary>Creates a scripted client with a retry policy.</summary>
	/// <param name="policy">The policy, or null for none.</param>
	/// <param name="script">The server's answers.</param>
	private static ScriptedRestClient CreateClient(IRestRetryPolicy policy, params Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>[] script)
		=> new(script) { RetryPolicy = policy };

	/// <summary>A policy whose waits are a few milliseconds, so that the tests stay fast.</summary>
	/// <param name="maxRetries">How many repetitions it allows.</param>
	private static RestRetryPolicy FastPolicy(int maxRetries)
		=> new(maxRetries, TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(10));

	/// <summary>Sends one request of the given method.</summary>
	/// <param name="client">The client.</param>
	/// <param name="method">GET, DELETE, POST or PATCH.</param>
	private static Task<RestClientTests.Reply> SendAsync(ScriptedRestClient client, string method)
		=> method switch {
			"GET" => client.GetAsync<RestClientTests.Reply>("items"),
			"DELETE" => client.DeleteAsync<RestClientTests.Reply>("items"),
			"POST" => client.PostAsync<RestClientTests.Reply>("items", new { Value = 1 }),
			"PATCH" => client.PatchAsync<RestClientTests.Reply>("items", new { Value = 1 }),
			_ => throw new ArgumentOutOfRangeException(nameof(method))
		};

	#region Inner Types

	/// <summary>Repeats every failure up to a limit, without waiting unless a wait is set, and counts how often it was asked.</summary>
	private sealed class RepeatEverythingPolicy : IRestRetryPolicy {

		/// <summary>How many repetitions are allowed.</summary>
		public int Limit { get; init; } = 5;

		/// <summary>The wait before each repetition.</summary>
		public TimeSpan Delay { get; init; }

		/// <summary>Called when the client asks for the wait, which it does after the failed attempt and before it waits.</summary>
		public Action WaitAsked { get; init; }

		/// <summary>How many times the client asked.</summary>
		public int Questions { get; private set; }

		/// <inheritdoc />
		public bool ShouldRetry(HttpRequestMessage request, HttpResponseMessage response, int attempt) {
			Questions++;
			return attempt < Limit;
		}

		/// <inheritdoc />
		public TimeSpan GetDelay(HttpRequestMessage request, HttpResponseMessage response, int attempt) {
			// Tell the test that the wait is about to begin.
			WaitAsked?.Invoke();
			return Delay;
		}

		/// <inheritdoc />
		public bool ShouldRetry(HttpRequestMessage request, Exception error, int attempt) {
			Questions++;
			return attempt < Limit;
		}

		/// <inheritdoc />
		public TimeSpan GetDelay(HttpRequestMessage request, Exception error, int attempt) {
			// Tell the test that the wait is about to begin.
			WaitAsked?.Invoke();
			return Delay;
		}
	}

	#endregion
}
