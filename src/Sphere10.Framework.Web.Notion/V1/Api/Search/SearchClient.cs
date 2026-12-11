// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Sends the search call of the Notion API through a REST client.</summary>
public sealed class SearchClient : ISearchClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the search endpoint.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public SearchClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default)
		=> _client.PostAsync<SearchResponse>("/v1/search", request, cancellationToken: cancellationToken);
}
