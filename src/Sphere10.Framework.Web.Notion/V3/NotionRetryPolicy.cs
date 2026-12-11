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
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// The repetition rules of Notion's private API. Every call of the API is a POST that only reads, so any of them is safe to send
/// again after a rate limit, a timeout, a server error or a broken connection.
/// </summary>
/// <remarks>
/// Notion holds a client that tripped its rate limit off for a fixed time, during which every attempt fails. A rate-limited request
/// that carries no <c>Retry-After</c> therefore waits <see cref="RateLimitCooldown"/>, plus a random part so that requests that
/// tripped the limit together do not resume together, instead of backing off from a short delay.
/// </remarks>
public class NotionRetryPolicy : RestRetryPolicy {

	/// <summary>Creates the policy.</summary>
	/// <param name="maxRetries">How many times a request is repeated at most.</param>
	/// <param name="rateLimitCooldown">The wait after a rate limit that names none, or null for a minute.</param>
	public NotionRetryPolicy(int maxRetries = 3, TimeSpan? rateLimitCooldown = null)
		: base(maxRetries, maxServerDelay: TimeSpan.FromSeconds(120)) {
		RateLimitCooldown = rateLimitCooldown ?? TimeSpan.FromSeconds(60);
	}

	/// <summary>The wait after a rate limit that names none.</summary>
	public TimeSpan RateLimitCooldown { get; }

	/// <inheritdoc />
	public override bool ShouldRetry(HttpRequestMessage request, HttpResponseMessage response, int attempt)
		=> response.StatusCode == HttpStatusCode.RequestTimeout ? attempt < MaxRetries && CanResend(request) : base.ShouldRetry(request, response, attempt);

	/// <inheritdoc />
	public override TimeSpan GetDelay(HttpRequestMessage request, HttpResponseMessage response, int attempt)
		=> response.StatusCode == HttpStatusCode.TooManyRequests && response.Headers.RetryAfter == null
			? RateLimitCooldown + TimeSpan.FromMilliseconds(Tools.Maths.RNG.NextDouble() * RateLimitCooldown.TotalMilliseconds / 4)
			: base.GetDelay(request, response, attempt);

	/// <summary>Every call of the private API reads, whatever its HTTP method.</summary>
	/// <param name="request">The request.</param>
	protected override bool IsIdempotent(HttpRequestMessage request)
		=> true;
}
