using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class DataSourcesClient {
	public async Task<ListDataSourceTemplatesResponse> ListDataSourceTemplatesAsync(
		ListDataSourceTemplatesRequest request,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.DataSourceId, nameof(request.DataSourceId), "DataSourceId cannot be null or empty.");
		IListDataSourceTemplatesPathParameters pathParameters = request;
		var endpoint = ApiEndpoints.DataSourcesApiUrls.ListDataSourceTemplates(pathParameters);
		IListDataSourceTemplatesQueryParameters queryParameters = request;
		var queryParams = new Dictionary<string, string>() {
			{ "name", queryParameters.Name },
			{ "start_cursor", queryParameters.StartCursor },
			{ "page_size", queryParameters.PageSize?.ToString() }
		};
		return await _restClient.GetAsync<ListDataSourceTemplatesResponse>(
			endpoint,
			queryParams: queryParams,
			cancellationToken: cancellationToken
		);
	}
}
