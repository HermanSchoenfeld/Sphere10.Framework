// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net.Http;

namespace Sphere10.Framework.Application;

/// <summary>
/// Repeats a failed request a limited number of times, waiting twice as long before each repetition. A rate-limited request (HTTP 429)
/// was not processed, so it is repeated whatever its method. A server fault (500, 502, 503 or 504), a network error and a timeout are
/// repeated only for a method that is safe to send twice, because the server may have processed the request.
/// </summary>
/// <remarks>
/// The wait starts at <see cref="InitialDelay"/>, never exceeds <see cref="MaxDelay"/> and has a random part of up to a second added,
/// so that clients that failed together do not return together. A wait the server asks for in <c>Retry-After</c> is used instead, up
/// to <see cref="MaxServerDelay"/>. A subclass narrows or widens the rules by overriding the members.
/// </remarks>
public class RestRetryPolicy : IRestRetryPolicy {

	/// <summary>Creates the policy.</summary>
	/// <param name="maxRetries">How many times a request is repeated at most.</param>
	/// <param name="initialDelay">The wait before the first repetition, or null for one second.</param>
	/// <param name="maxDelay">The longest wait the policy works out itself, or null for a minute.</param>
	/// <param name="maxServerDelay">The longest wait accepted from the server, or null for a minute.</param>
	public RestRetryPolicy(int maxRetries = 3, TimeSpan? initialDelay = null, TimeSpan? maxDelay = null, TimeSpan? maxServerDelay = null) {
		Guard.ArgumentGTE(maxRetries, 0, nameof(maxRetries));
		MaxRetries = maxRetries;
		InitialDelay = initialDelay ?? TimeSpan.FromSeconds(1);
		MaxDelay = maxDelay ?? TimeSpan.FromSeconds(60);
		MaxServerDelay = maxServerDelay ?? TimeSpan.FromSeconds(60);
	}

	/// <summary>How many times a request is repeated at most.</summary>
	public int MaxRetries { get; }

	/// <summary>The wait before the first repetition, which doubles for each one after it.</summary>
	public TimeSpan InitialDelay { get; }

	/// <summary>The longest wait the policy works out itself, before the random part is added.</summary>
	public TimeSpan MaxDelay { get; }

	/// <summary>The longest wait accepted from the server's <c>Retry-After</c> header.</summary>
	public TimeSpan MaxServerDelay { get; }

	/// <inheritdoc />
	public virtual bool ShouldRetry(HttpRequestMessage request, HttpResponseMessage response, int attempt)
		=> attempt < MaxRetries && CanResend(request) && (int)response.StatusCode switch {
			429 => true,
			500 or 502 or 503 or 504 => IsIdempotent(request),
			_ => false
		};

	/// <inheritdoc />
	public virtual TimeSpan GetDelay(HttpRequestMessage request, HttpResponseMessage response, int attempt) {
		// The header holds a number of seconds or a point in time. A wait in the past counts as none asked for.
		var header = response.Headers.RetryAfter;
		var serverDelay = header?.Delta ?? header?.Date - DateTimeOffset.UtcNow;
		if (serverDelay is not { } wait || wait < TimeSpan.Zero)
			return GetBackoff(attempt);

		return wait > MaxServerDelay ? MaxServerDelay : wait;
	}

	/// <inheritdoc />
	public virtual bool ShouldRetry(HttpRequestMessage request, Exception error, int attempt)
		=> attempt < MaxRetries && CanResend(request) && IsIdempotent(request);

	/// <inheritdoc />
	public virtual TimeSpan GetDelay(HttpRequestMessage request, Exception error, int attempt)
		=> GetBackoff(attempt);

	/// <summary>Whether the request has the same effect when the server processes it twice (GET, HEAD, OPTIONS, PUT and DELETE).</summary>
	/// <param name="request">The request.</param>
	protected virtual bool IsIdempotent(HttpRequestMessage request)
		=> request.Method == HttpMethod.Get || request.Method == HttpMethod.Head || request.Method == HttpMethod.Options || request.Method == HttpMethod.Put ||
		   request.Method == HttpMethod.Delete;

	/// <summary>Whether the request's body can be sent again. Text and bytes can, a stream is read once and cannot.</summary>
	/// <param name="request">The request.</param>
	protected virtual bool CanResend(HttpRequestMessage request)
		=> request.Content is null or ByteArrayContent;

	/// <summary>
	/// The wait after a failed attempt: the initial delay doubled for each earlier attempt and capped, plus a random part of up to a
	/// second that never exceeds the wait itself.
	/// </summary>
	/// <param name="attempt">The attempt that failed, from zero.</param>
	protected TimeSpan GetBackoff(int attempt) {
		// A large attempt number doubles to infinity, which the cap brings back.
		var doubled = InitialDelay.TotalMilliseconds * Math.Pow(2, attempt);
		var capped = Math.Min(doubled, MaxDelay.TotalMilliseconds);
		return TimeSpan.FromMilliseconds(capped + Tools.Maths.RNG.NextDouble() * Math.Min(capped, 1000));
	}
}
