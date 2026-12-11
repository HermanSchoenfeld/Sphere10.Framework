using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class DataSourcesClient {
	public async Task<QueryDataSourceResponse> QueryAsync(
		QueryDataSourceRequest request,
		CancellationToken cancellationToken = default) {
		IQueryDataSourcePathParameters pathParameters = request;
		Guard.ArgumentNotNull(pathParameters, nameof(request));
		Guard.ArgumentNotNull(pathParameters.DataSourceId, nameof(pathParameters.DataSourceId));
		IQueryDataSourceBodyParameters body = request;
		Guard.ArgumentNotNull(body, nameof(request));
		var path = ApiEndpoints.DataSourcesApiUrls.Query(pathParameters);
		var queryParameters = request as IQueryDataSourceQueryParameters;
		var queryParams = queryParameters.FilterProperties?
			.Select(x => new KeyValuePair<string, string>("filter_properties", x));

		// Create a clean body request with only the properties that should be serialized
		var bodyRequest = QueryDataSourceBodyRequest.FromRequest(request);
		return await _restClient.PostAsync<QueryDataSourceResponse>(
			path,
			bodyRequest,
			queryParams,
			cancellationToken: cancellationToken
		);
	}
}
