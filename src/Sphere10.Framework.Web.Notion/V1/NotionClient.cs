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
/// A client of the Notion API version 1. Create it with an integration's token and call the endpoint families through its properties:
/// <code>
/// using var notion = new NotionClient("secret_...");
/// var page = await notion.Pages.RetrieveAsync(pageId);
/// </code>
/// </summary>
/// <remarks>
/// The client is the Framework's <see cref="RestClient"/> with the integration's token and the API version on every request, and with
/// Notion's error replies raised as <see cref="NotionApiException"/>. Its own REST calls reach an endpoint the families do not cover.
/// Derive from it to replace the HTTP pipeline, for example with one that answers without a network.
/// </remarks>
public class NotionClient : RestClient, INotionClient {

	private readonly string _authToken;
	private readonly string _notionVersion;

	/// <summary>Creates a client that signs its requests with a token and sends each request once.</summary>
	/// <param name="authToken">The token of the integration, or the access token of an OAuth connection.</param>
	/// <param name="logger">Receives each request and reply at debug level, or null for no logging.</param>
	public NotionClient(string authToken, ILogger logger = null)
		: this(new NotionClientOptions { AuthToken = authToken }, logger) {
	}

	/// <summary>Creates a client from options.</summary>
	/// <param name="options">The token, and optionally the address, API version, retry policy and time limit.</param>
	/// <param name="logger">Receives each request, reply and repetition at debug level, or null for no logging.</param>
	public NotionClient(NotionClientOptions options, ILogger logger = null)
		: base(options?.BaseUrl ?? NotionClientOptions.DefaultBaseUrl, logger: logger) {
		// The options decide how every request is signed, repeated and limited.
		Guard.ArgumentNotNull(options, nameof(options));
		_authToken = options.AuthToken;
		_notionVersion = options.NotionVersion ?? NotionClientOptions.DefaultNotionVersion;
		RetryPolicy = options.RetryPolicy;
		RequestTimeout = options.RequestTimeout;

		// Each endpoint family sends through this client.
		Authentication = new AuthenticationClient(this);
		Users = new UsersClient(this);
		Databases = new DatabasesClient(this);
		Pages = new PagesClient(this);
		Search = new SearchClient(this);
		Blocks = new BlocksClient(this);
		Comments = new CommentsClient(this);
		FileUploads = new FileUploadsClient(this);
		DataSources = new DataSourcesClient(this);
		Views = new ViewsClient(this);
		Emojis = new EmojisClient(this);
	}

	/// <inheritdoc />
	public IAuthenticationClient Authentication { get; }

	/// <inheritdoc />
	public IUsersClient Users { get; }

	/// <inheritdoc />
	public IDatabasesClient Databases { get; }

	/// <inheritdoc />
	public IPagesClient Pages { get; }

	/// <inheritdoc />
	public ISearchClient Search { get; }

	/// <inheritdoc />
	public IBlocksClient Blocks { get; }

	/// <inheritdoc />
	public ICommentsClient Comments { get; }

	/// <inheritdoc />
	public IFileUploadsClient FileUploads { get; }

	/// <inheritdoc />
	public IDataSourcesClient DataSources { get; }

	/// <inheritdoc />
	public IViewsClient Views { get; }

	/// <inheritdoc />
	public IEmojisClient Emojis { get; }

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
