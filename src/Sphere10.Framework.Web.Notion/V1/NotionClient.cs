// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// A client of the Notion API version 1. Create it with an integration's token and call the endpoint families through its properties:
/// <code>
/// using var notion = new NotionClient("secret_...");
/// var page = await notion.Pages.RetrieveAsync(pageId);
/// </code>
/// </summary>
/// <remarks>
/// A client created from a token or options owns its <see cref="NotionRestClient"/> and releases it when disposed. A client created
/// over a transport leaves that transport to the caller, which lets several clients share one or a test answer without a network.
/// </remarks>
public class NotionClient : INotionClient {

	private readonly IDisposable _ownedTransport;

	/// <summary>Creates a client that signs its requests with a token and sends each request once.</summary>
	/// <param name="authToken">The token of the integration, or the access token of an OAuth connection.</param>
	/// <param name="logger">Receives each request and reply at debug level, or null for no logging.</param>
	public NotionClient(string authToken, ILogger logger = null)
		: this(new NotionClientOptions { AuthToken = authToken }, logger) {
	}

	/// <summary>Creates a client from options, with a transport of its own.</summary>
	/// <param name="options">The token, and optionally the address, API version, retry policy and time limit.</param>
	/// <param name="logger">Receives each request, reply and repetition at debug level, or null for no logging.</param>
	public NotionClient(NotionClientOptions options, ILogger logger = null)
		: this(new NotionRestClient(options, logger)) {
		_ownedTransport = (IDisposable)RestClient;
	}

	/// <summary>Creates a client over a transport that the caller owns.</summary>
	/// <param name="restClient">The transport, usually a <see cref="NotionRestClient"/>.</param>
	public NotionClient(IRestClient restClient) {
		Guard.ArgumentNotNull(restClient, nameof(restClient));
		RestClient = restClient;
		AuthenticationClient = new AuthenticationClient(restClient);
		Users = new UsersClient(restClient);
		Databases = new DatabasesClient(restClient);
		Pages = new PagesClient(restClient);
		Search = new SearchClient(restClient);
		Blocks = new BlocksClient(restClient);
		Comments = new CommentsClient(restClient);
		FileUploads = new FileUploadsClient(restClient);
		DataSources = new DataSourcesClient(restClient);
		Views = new ViewsClient(restClient);
		Emojis = new EmojisClient(restClient);
	}

	/// <inheritdoc />
	public IAuthenticationClient AuthenticationClient { get; }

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

	/// <inheritdoc />
	public IRestClient RestClient { get; }

	/// <summary>Releases the transport the client created. A transport it was given stays open.</summary>
	public void Dispose()
		=> _ownedTransport?.Dispose();
}
