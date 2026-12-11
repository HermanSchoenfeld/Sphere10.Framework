// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Sends the data source calls of the Notion API through a REST client.</summary>
public sealed class DataSourcesClient : IDataSourcesClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the data source endpoints.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public DataSourcesClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<DataSource> RetrieveAsync(RetrieveDataSourceRequest request, CancellationToken cancellationToken = default) {
		// The data source is named in the address, so a request without its ID is refused.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.DataSourceId, nameof(request.DataSourceId), "DataSourceId cannot be null or empty.");
		return _client.GetAsync<DataSource>($"/v1/data_sources/{request.DataSourceId}", cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<DataSource> CreateAsync(CreateDataSourceRequest request, CancellationToken cancellationToken = default) {
		// A data source needs a parent database and a property schema.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNull(request.Parent, nameof(request.Parent));
		if (request.Parent is DatabaseParentRequest databaseParent)
			Guard.ArgumentNotNullOrWhitespace(
				databaseParent.DatabaseId,
				nameof(request.Parent),
				"DatabaseId in Parent cannot be null or empty when Parent is of type DatabaseParentRequest."
			);
		Guard.Argument(request.Properties != null, nameof(request.Properties), "Properties cannot be null or empty.");

		// The request is the body as it stands.
		return _client.PostAsync<DataSource>("/v1/data_sources", request, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<DataSource> UpdateAsync(UpdateDataSourceRequest request, CancellationToken cancellationToken = default) {
		// The data source is named in the address. The request is the body, and its ID stays out of the JSON.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNull(request.DataSourceId, nameof(request.DataSourceId));
		return _client.PatchAsync<DataSource>($"/v1/data_sources/{request.DataSourceId}", request, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<ListDataSourceTemplatesResponse> ListDataSourceTemplatesAsync(ListDataSourceTemplatesRequest request, CancellationToken cancellationToken = default) {
		// The data source is named in the address, so a request without its ID is refused.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.DataSourceId, nameof(request.DataSourceId), "DataSourceId cannot be null or empty.");

		// The name filter and the page are chosen in the query string. A parameter without a value is left out of the address.
		var query = new Dictionary<string, string> {
			["name"] = request.Name,
			["start_cursor"] = request.StartCursor,
			["page_size"] = request.PageSize?.ToString()
		};
		return _client.GetAsync<ListDataSourceTemplatesResponse>($"/v1/data_sources/{request.DataSourceId}/templates", query, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<QueryDataSourceResponse> QueryAsync(QueryDataSourceRequest request, CancellationToken cancellationToken = default) {
		// The data source is named in the address.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNull(request.DataSourceId, nameof(request.DataSourceId));

		// Each property to return is one filter_properties parameter of the query string. The request is the body, and these and its ID stay out of the JSON.
		var query = request.FilterProperties?.Select(property => new KeyValuePair<string, string>("filter_properties", property));
		return _client.PostAsync<QueryDataSourceResponse>($"/v1/data_sources/{request.DataSourceId}/query", request, query, cancellationToken: cancellationToken);
	}
}
