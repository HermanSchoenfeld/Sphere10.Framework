// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// <see cref="RestRetryPolicy"/> works out its waits by doubling, accepts the wait a server asks for up to a limit, and never repeats
/// a request whose body can be read once.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class RestRetryPolicyTests {

	/// <summary>The wait doubles with each attempt and carries a random part no longer than itself.</summary>
	[TestCase(0, 100)]
	[TestCase(1, 200)]
	[TestCase(3, 800)]
	public void WaitDoublesWithEachAttempt(int attempt, int expectedMilliseconds) {
		// Ask for the wait after a network error.
		var policy = new RestRetryPolicy(5, TimeSpan.FromMilliseconds(100), TimeSpan.FromSeconds(10));
		using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.test/items");
		var delay = policy.GetDelay(request, new HttpRequestException("reset"), attempt);

		// It is the doubled delay plus at most as much again.
		Assert.That(delay.TotalMilliseconds, Is.InRange(expectedMilliseconds, expectedMilliseconds * 2));
	}

	/// <summary>The policy's own wait never exceeds its cap by more than the random second.</summary>
	[Test]
	public void WaitIsCapped() {
		// An attempt far beyond the cap, and one whose doubling overflows.
		var policy = new RestRetryPolicy(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(4));
		using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.test/items");

		// Both waits are the cap plus the random part.
		Assert.That(policy.GetDelay(request, new TimeoutException(), 10).TotalSeconds, Is.InRange(4, 5));
		Assert.That(policy.GetDelay(request, new TimeoutException(), 5000).TotalSeconds, Is.InRange(4, 5));
	}

	/// <summary>The wait a server asks for is used as it is, up to the limit for server waits.</summary>
	[TestCase(2, 2)]
	[TestCase(600, 30)]
	public void ServerWaitIsUsedUpToItsLimit(int askedSeconds, int expectedSeconds) {
		// The server asks for a wait in seconds.
		var policy = new RestRetryPolicy(maxServerDelay: TimeSpan.FromSeconds(30));
		using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.test/items");
		using var response = new HttpResponseMessage((HttpStatusCode)429);
		response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(askedSeconds));

		// The policy waits that long, or its limit.
		Assert.That(policy.GetDelay(request, response, 0), Is.EqualTo(TimeSpan.FromSeconds(expectedSeconds)));
	}

	/// <summary>A server wait given as a point in time is honoured, and one in the past counts as none.</summary>
	[Test]
	public void ServerWaitMayBeAPointInTime() {
		// One answer names a time ten seconds ahead, the other a time that has passed.
		var policy = new RestRetryPolicy(3, TimeSpan.FromMilliseconds(100));
		using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.test/items");
		using var ahead = new HttpResponseMessage((HttpStatusCode)429);
		ahead.Headers.RetryAfter = new RetryConditionHeaderValue(DateTimeOffset.UtcNow.AddSeconds(10));
		using var passed = new HttpResponseMessage((HttpStatusCode)429);
		passed.Headers.RetryAfter = new RetryConditionHeaderValue(DateTimeOffset.UtcNow.AddSeconds(-10));

		// The first waits about ten seconds, the second falls back to the policy's own wait.
		Assert.That(policy.GetDelay(request, ahead, 0).TotalSeconds, Is.InRange(8, 10));
		Assert.That(policy.GetDelay(request, passed, 0).TotalMilliseconds, Is.InRange(100, 200));
	}

	/// <summary>A request with a stream for a body is never repeated, because the stream is read once.</summary>
	[Test]
	public void StreamedRequestIsNeverRepeated() {
		// A rate-limited upload and the same request with text.
		var policy = new RestRetryPolicy();
		using var upload = new HttpRequestMessage(HttpMethod.Post, "https://api.test/upload") { Content = new StreamContent(new MemoryStream(new byte[4])) };
		using var text = new HttpRequestMessage(HttpMethod.Post, "https://api.test/upload") { Content = new StringContent("{}") };
		using var response = new HttpResponseMessage((HttpStatusCode)429);

		// Only the text can be sent again.
		Assert.That(policy.ShouldRetry(upload, response, 0), Is.False);
		Assert.That(policy.ShouldRetry(text, response, 0), Is.True);
	}

	/// <summary>The attempt limit applies to answers and to network errors alike.</summary>
	[Test]
	public void AttemptsBeyondTheLimitAreNotRepeated() {
		// A policy of two repetitions.
		var policy = new RestRetryPolicy(2);
		using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.test/items");
		using var response = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

		// Attempts 0 and 1 are repeated, attempt 2 is not.
		Assert.That(policy.ShouldRetry(request, response, 1), Is.True);
		Assert.That(policy.ShouldRetry(request, response, 2), Is.False);
		Assert.That(policy.ShouldRetry(request, new HttpRequestException(), 1), Is.True);
		Assert.That(policy.ShouldRetry(request, new HttpRequestException(), 2), Is.False);
	}
}
