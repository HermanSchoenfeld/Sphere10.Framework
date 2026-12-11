// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// The transport of Notion's private API. It is the Framework's <see cref="RestClient"/> with the session cookie on every request and
/// with Notion's error replies raised as <see cref="NotionApiException"/>.
/// </summary>
/// <remarks>
/// <see cref="NotionClient"/> creates one from its options. Create one yourself to share a transport between clients, or derive from
/// it to replace the HTTP pipeline, and pass it to the client, which then leaves its disposal to you.
/// </remarks>
public class NotionRestClient : RestClient {

	private readonly string _tokenV2;
	private readonly string _activeUserId;
	private readonly string _userAgent;

	/// <summary>Creates the transport.</summary>
	/// <param name="options">The session token, and optionally the address, acting user, retry policy and time limit.</param>
	/// <param name="logger">Receives each request, reply and repetition at debug level, or null for no logging.</param>
	public NotionRestClient(NotionClientOptions options, ILogger logger = null)
		: base(options?.BaseUrl ?? NotionClientOptions.DefaultBaseUrl, new JsonSerializerSettings(), logger) {
		Guard.ArgumentNotNull(options, nameof(options));
		_tokenV2 = options.TokenV2;
		_activeUserId = options.ActiveUserId;
		_userAgent = options.UserAgent;
		RetryPolicy = options.RetryPolicy;
		RequestTimeout = options.RequestTimeout;
	}

	/// <summary>Adds the session cookie, and the acting user when one was chosen. A client without a token sends neither and reads public pages.</summary>
	/// <param name="httpRequest">The request about to be sent.</param>
	protected override void PrepareHttpRequestInternal(HttpRequestMessage httpRequest) {
		// The handler keeps no cookies of its own, so the header is the only cookie sent.
		if (!string.IsNullOrEmpty(_tokenV2))
			httpRequest.Headers.TryAddWithoutValidation("Cookie", $"token_v2={_tokenV2}");
		if (!string.IsNullOrEmpty(_activeUserId))
			httpRequest.Headers.Add("x-notion-active-user-header", _activeUserId);
		if (!string.IsNullOrEmpty(_userAgent))
			httpRequest.Headers.TryAddWithoutValidation("User-Agent", _userAgent);
	}

	/// <summary>Creates a handler that keeps no cookies, so a reply of Notion cannot replace the session the options chose.</summary>
	protected override HttpMessageHandler CreateHttpMessageHandler()
		=> new HttpClientHandler { UseCookies = false };

	/// <summary>Makes a <see cref="NotionApiException"/> of an error reply.</summary>
	/// <param name="response">The reply that reports the error.</param>
	protected override async Task<Exception> BuildExceptionAsync(HttpResponseMessage response) {
		// Notion describes an error as JSON. A reply that is not JSON, such as a gateway's page, keeps its status alone.
		var body = await response.Content.ReadAsStringAsync();
		var error = string.IsNullOrWhiteSpace(body) ? null : Tools.Exceptions.TryOrDefault(() => JsonConvert.DeserializeObject<NotionApiError>(body), null);
		return new NotionApiException(
			response.StatusCode,
			error?.Name,
			error?.ErrorId,
			error?.Message ?? $"Notion answered {(int)response.StatusCode} {response.ReasonPhrase}"
		);
	}
}
