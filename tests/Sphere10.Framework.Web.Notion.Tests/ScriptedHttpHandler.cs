// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.Tests;

/// <summary>
/// An HTTP handler that answers from a script instead of the network and keeps what was sent. An answer is scripted for one endpoint
/// or for any. A request takes the next answer of its endpoint, or the next of the answers for any endpoint when its own has none,
/// and the last answer of a script serves every request after it.
/// </summary>
public sealed class ScriptedHttpHandler : HttpMessageHandler {

	private readonly List<ScriptedAnswer> _answers = new();
	private readonly List<SentRequest> _requests = new();

	/// <summary>The requests received so far, in order.</summary>
	public SentRequest[] Requests {
		get {
			using (Tools.Threads.EnterLockScope(_requests))
				return _requests.ToArray();
		}
	}

	/// <summary>Adds an answer to the script.</summary>
	/// <param name="json">The body, or null for none.</param>
	/// <param name="status">The HTTP status.</param>
	/// <param name="endpoint">The end of the path of the requests the answer is for, or null for requests to any endpoint without answers of its own.</param>
	public void Answer(string json, HttpStatusCode status = HttpStatusCode.OK, string endpoint = null) {
		// The script is read by the handler on whichever thread sends.
		using (Tools.Threads.EnterLockScope(_requests))
			_answers.Add(new ScriptedAnswer(status, json, endpoint));
	}

	/// <inheritdoc />
	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
		// A request that is already cancelled is not sent, as with a real handler.
		cancellationToken.ThrowIfCancellationRequested();

		// Keep what was sent, because the request is disposed after its attempt.
		var body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
		var sent = new SentRequest(
			request.Method,
			request.RequestUri.AbsolutePath,
			request.RequestUri.Query,
			request.Headers.ToDictionary(header => header.Key, header => string.Join(",", header.Value)),
			request.Content?.Headers.ContentType?.MediaType,
			body
		);

		// Take the step of this request in the script of its endpoint. The last answer serves every request after it.
		ScriptedAnswer answer;
		using (Tools.Threads.EnterLockScope(_requests)) {
			var isScripted = _answers.Any(candidate => candidate.IsFor(sent));
			var script = _answers.Where(candidate => isScripted ? candidate.IsFor(sent) : candidate.Endpoint == null).ToArray();
			Guard.Ensure(script.Length > 0, $"The script has no answer for {sent.Method} {sent.Path}");
			var earlier = _requests.Count(other => isScripted ? other.Path == sent.Path : !_answers.Any(candidate => candidate.IsFor(other)));
			answer = script[Math.Min(earlier, script.Length - 1)];
			_requests.Add(sent);
		}

		// A reply without a body carries no content at all.
		var reply = new HttpResponseMessage(answer.Status);
		if (answer.Json != null)
			reply.Content = new StringContent(answer.Json, Encoding.UTF8, "application/json");
		return reply;
	}

	#region Inner Types

	/// <summary>One step of the script.</summary>
	/// <param name="Status">The HTTP status of the reply.</param>
	/// <param name="Json">The body of the reply, or null for none.</param>
	/// <param name="Endpoint">The end of the path of the requests the step answers, or null for any.</param>
	private record ScriptedAnswer(HttpStatusCode Status, string Json, string Endpoint) {

		/// <summary>Whether the step was scripted for the endpoint of a request.</summary>
		/// <param name="request">The request.</param>
		public bool IsFor(SentRequest request)
			=> Endpoint != null && request.Path.EndsWith(Endpoint, StringComparison.Ordinal);
	}

	#endregion
}
