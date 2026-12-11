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
/// Decides whether a <see cref="RestClient"/> sends a failed request again and how long it waits first. A request fails either with
/// an answer that reports an error or without an answer, through a network error or the client's time limit.
/// </summary>
/// <remarks>
/// The client asks after every failed attempt and counts attempts from zero, so attempt 0 is the first failure. A policy that answers
/// true for a request must be able to stop, or the client repeats the request for ever.
/// </remarks>
public interface IRestRetryPolicy {

	/// <summary>Whether a request that the server answered with an error is sent again.</summary>
	/// <param name="request">The request that failed.</param>
	/// <param name="response">The answer, whose status reports the error.</param>
	/// <param name="attempt">The attempt that failed, from zero.</param>
	bool ShouldRetry(HttpRequestMessage request, HttpResponseMessage response, int attempt);

	/// <summary>How long the client waits before it repeats a request that the server answered with an error.</summary>
	/// <param name="request">The request that failed.</param>
	/// <param name="response">The answer, whose status reports the error.</param>
	/// <param name="attempt">The attempt that failed, from zero.</param>
	TimeSpan GetDelay(HttpRequestMessage request, HttpResponseMessage response, int attempt);

	/// <summary>Whether a request that got no answer is sent again.</summary>
	/// <param name="request">The request that failed.</param>
	/// <param name="error">The network error, or the <see cref="TimeoutException"/> of the client's time limit.</param>
	/// <param name="attempt">The attempt that failed, from zero.</param>
	bool ShouldRetry(HttpRequestMessage request, Exception error, int attempt);

	/// <summary>How long the client waits before it repeats a request that got no answer.</summary>
	/// <param name="request">The request that failed.</param>
	/// <param name="error">The network error, or the <see cref="TimeoutException"/> of the client's time limit.</param>
	/// <param name="attempt">The attempt that failed, from zero.</param>
	TimeSpan GetDelay(HttpRequestMessage request, Exception error, int attempt);
}
