// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Sends the view and view query calls of the Notion API through a REST client.</summary>
public sealed class ViewsClient : IViewsClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the view endpoints.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public ViewsClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<PaginatedList<View>> ListAsync(ListViewsRequest request, CancellationToken cancellationToken = default) {
		// The database or data source and the page are chosen in the query string. Only the values that were given travel.
		Guard.ArgumentNotNull(request, nameof(request));
		var query = new Dictionary<string, string>();
		if (!string.IsNullOrEmpty(request.DatabaseId))
			query["database_id"] = request.DatabaseId;
		if (!string.IsNullOrEmpty(request.DataSourceId))
			query["data_source_id"] = request.DataSourceId;
		if (!string.IsNullOrEmpty(request.StartCursor))
			query["start_cursor"] = request.StartCursor;
		if (request.PageSize.HasValue)
			query["page_size"] = request.PageSize.Value.ToString();
		return _client.GetAsync<PaginatedList<View>>("/v1/views", query, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<View> CreateAsync(CreateViewRequest request, CancellationToken cancellationToken = default) {
		// The request is the body as it stands.
		Guard.ArgumentNotNull(request, nameof(request));
		return _client.PostAsync<View>("/v1/views", request, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<View> RetrieveAsync(string viewId, CancellationToken cancellationToken = default) {
		// The view is named in the address, so a missing or blank ID is refused.
		Guard.ArgumentNotNullOrWhitespace(viewId, nameof(viewId), "viewId cannot be null or empty.");
		return _client.GetAsync<View>($"/v1/views/{viewId}", cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<View> UpdateAsync(UpdateViewRequest request, CancellationToken cancellationToken = default) {
		// The view is named in the address. The request is the body, and its ID stays out of the JSON.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.ViewId, nameof(request.ViewId), "ViewId cannot be null or empty.");
		return _client.PatchAsync<View>($"/v1/views/{request.ViewId}", request, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<View> DeleteAsync(string viewId, CancellationToken cancellationToken = default) {
		// The view is named in the address, so a missing or blank ID is refused.
		Guard.ArgumentNotNullOrWhitespace(viewId, nameof(viewId), "viewId cannot be null or empty.");
		return _client.DeleteAsync<View>($"/v1/views/{viewId}", cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<ViewQueryResponse> CreateQueryAsync(CreateViewQueryRequest request, CancellationToken cancellationToken = default) {
		// The view is named in the address. The request is the body, and its view ID stays out of the JSON.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.ViewId, nameof(request.ViewId), "ViewId cannot be null or empty.");
		return _client.PostAsync<ViewQueryResponse>($"/v1/views/{request.ViewId}/queries", request, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<PaginatedList<PageReference>> GetQueryResultsAsync(GetViewQueryResultsRequest request, CancellationToken cancellationToken = default) {
		// The view and its query are named in the address, so a request without either ID is refused.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.ViewId, nameof(request.ViewId), "ViewId cannot be null or empty.");
		Guard.ArgumentNotNullOrWhitespace(request.QueryId, nameof(request.QueryId), "QueryId cannot be null or empty.");

		// The page is chosen in the query string. Only the values that were given travel.
		var query = new Dictionary<string, string>();
		if (!string.IsNullOrEmpty(request.StartCursor))
			query["start_cursor"] = request.StartCursor;
		if (request.PageSize.HasValue)
			query["page_size"] = request.PageSize.Value.ToString();
		return _client.GetAsync<PaginatedList<PageReference>>($"/v1/views/{request.ViewId}/queries/{request.QueryId}", query, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<DeletedViewQueryResponse> DeleteQueryAsync(DeleteViewQueryRequest request, CancellationToken cancellationToken = default) {
		// The view and its query are named in the address, so a request without either ID is refused.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.ViewId, nameof(request.ViewId), "ViewId cannot be null or empty.");
		Guard.ArgumentNotNullOrWhitespace(request.QueryId, nameof(request.QueryId), "QueryId cannot be null or empty.");
		return _client.DeleteAsync<DeletedViewQueryResponse>($"/v1/views/{request.ViewId}/queries/{request.QueryId}", cancellationToken: cancellationToken);
	}
}
