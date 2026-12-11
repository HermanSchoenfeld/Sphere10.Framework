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

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// A <see cref="RestClient"/> whose requests are answered by a script instead of a network. Each request takes the next step of the
/// script, the last step answers every request after it, and what was sent is kept in <see cref="Requests"/>.
/// </summary>
public class ScriptedRestClient : RestClient {

	private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>[] _script;
	private readonly List<SentRequest> _requests = new();

	/// <summary>Creates a client that answers by the script.</summary>
	/// <param name="script">The steps, each of which answers one request or throws.</param>
	public ScriptedRestClient(params Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>[] script)
		: base("https://api.test/base") {
		_script = script;
	}

	/// <summary>The requests sent so far, in order.</summary>
	public SentRequest[] Requests {
		get {
			using (Tools.Threads.EnterLockScope(_requests))
				return _requests.ToArray();
		}
	}

	/// <summary>How many times the handler was released.</summary>
	public int HandlerDisposals { get; private set; }

	/// <summary>A step that answers with a status and a JSON body.</summary>
	/// <param name="status">The HTTP status.</param>
	/// <param name="json">The body, or null for none.</param>
	/// <param name="retryAfter">The value of the <c>Retry-After</c> header, or null for none.</param>
	public static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Answer(HttpStatusCode status, string json = null, TimeSpan? retryAfter = null)
		=> (_, _) => {
			var response = new HttpResponseMessage(status);
			if (json != null)
				response.Content = new StringContent(json, Encoding.UTF8, "application/json");
			if (retryAfter.HasValue)
				response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(retryAfter.Value);
			return Task.FromResult(response);
		};

	/// <summary>A step that fails as a broken connection does.</summary>
	public static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> NetworkError()
		=> (_, _) => throw new HttpRequestException("The connection was reset");

	/// <summary>A step that never answers, and ends only when the request is cancelled.</summary>
	public static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> NoAnswer()
		=> async (_, cancellationToken) => {
			await Task.Delay(Timeout.Infinite, cancellationToken);
			return null;
		};

	/// <inheritdoc />
	protected override void PrepareHttpRequestInternal(HttpRequestMessage httpRequest)
		=> httpRequest.Headers.Add("X-Prepared", "default");

	/// <inheritdoc />
	protected override HttpMessageHandler CreateHttpMessageHandler()
		=> new ScriptHandler(this);

	#region Inner Types

	/// <summary>What one request held when it was sent.</summary>
	/// <param name="Method">The HTTP method.</param>
	/// <param name="Url">The full address with its query.</param>
	/// <param name="Headers">The request headers, each with its values joined by a comma.</param>
	/// <param name="ContentType">The media type of the body, or null without a body.</param>
	/// <param name="Body">The body as text, or null without a body.</param>
	public record SentRequest(HttpMethod Method, string Url, IDictionary<string, string> Headers, string ContentType, string Body);

	/// <summary>Records each request and answers it with the next step of the script.</summary>
	private sealed class ScriptHandler : HttpMessageHandler {
		private readonly ScriptedRestClient _owner;

		/// <summary>Creates the handler.</summary>
		/// <param name="owner">The client whose script is played.</param>
		public ScriptHandler(ScriptedRestClient owner)
			=> _owner = owner;

		/// <inheritdoc />
		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
			// Keep what was sent, because the request is disposed after its attempt.
			var body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
			var sent = new SentRequest(
				request.Method,
				request.RequestUri.ToString(),
				request.Headers.ToDictionary(header => header.Key, header => string.Join(",", header.Value)),
				request.Content?.Headers.ContentType?.MediaType,
				body
			);
			int index;
			using (Tools.Threads.EnterLockScope(_owner._requests)) {
				index = _owner._requests.Count;
				_owner._requests.Add(sent);
			}

			// Play the step of this request.
			return await _owner._script[Math.Min(index, _owner._script.Length - 1)](request, cancellationToken);
		}

		/// <inheritdoc />
		protected override void Dispose(bool disposing) {
			if (disposing)
				_owner.HandlerDisposals++;
			base.Dispose(disposing);
		}
	}

	#endregion
}
