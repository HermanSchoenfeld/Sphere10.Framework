// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// The transport of the Notion API version 1. It is the Framework's <see cref="RestClient"/> with the integration's token and the API
/// version on every request, and with Notion's error replies raised as <see cref="NotionApiException"/>.
/// </summary>
/// <remarks>
/// <see cref="NotionClient"/> creates one from its options. Create one yourself to share a transport between clients, or derive from
/// it to replace the HTTP pipeline, and pass it to the client, which then leaves its disposal to you.
/// </remarks>
public class NotionRestClient : RestClient {

	private readonly string _authToken;
	private readonly string _notionVersion;

	/// <summary>Creates the transport.</summary>
	/// <param name="options">The token, and optionally the address, API version, retry policy and time limit.</param>
	/// <param name="logger">Receives each request, reply and repetition at debug level, or null for no logging.</param>
	public NotionRestClient(NotionClientOptions options, ILogger logger = null)
		: base(options?.BaseUrl ?? NotionClientOptions.DefaultBaseUrl, logger: logger) {
		Guard.ArgumentNotNull(options, nameof(options));
		_authToken = options.AuthToken;
		_notionVersion = options.NotionVersion ?? NotionClientOptions.DefaultNotionVersion;
		RetryPolicy = options.RetryPolicy;
		RequestTimeout = options.RequestTimeout;
	}

	/// <summary>Signs the request with the integration's token and states the API version. A call's own <c>Authorization</c> header replaces the token.</summary>
	/// <param name="httpRequest">The request about to be sent.</param>
	protected override void PrepareHttpRequestInternal(HttpRequestMessage httpRequest) {
		httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _authToken);
		httpRequest.Headers.Add("Notion-Version", _notionVersion);
	}

	/// <summary>Makes a <see cref="NotionApiException"/> of an error reply, or a <see cref="NotionApiRateLimitException"/> when Notion is rate limiting.</summary>
	/// <param name="response">The reply that reports the error.</param>
	protected override async Task<Exception> BuildExceptionAsync(HttpResponseMessage response) {
		// Notion describes an error as JSON. A reply that is not JSON, such as a gateway's page, keeps its status alone.
		var body = await response.Content.ReadAsStringAsync();
		var error = string.IsNullOrWhiteSpace(body) ? null : Tools.Exceptions.TryOrDefault(() => JsonConvert.DeserializeObject<NotionApiErrorResponse>(body), null);

		// A rate-limited reply says how long to wait.
		if (error?.ErrorCode == NotionAPIErrorCode.RateLimited)
			return new NotionApiRateLimitException(response.StatusCode, error.ErrorCode, error.Message, response.Headers.RetryAfter?.Delta);
		return new NotionApiException(response.StatusCode, error?.ErrorCode, error?.Message);
	}
}
