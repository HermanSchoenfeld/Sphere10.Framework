using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class DataSourcesClient {
	public async Task<DataSource> RetrieveAsync(
		RetrieveDataSourceRequest request,
		CancellationToken cancellationToken = default) {
		IRetrieveDataSourcePathParameters pathParameters = request;
		Guard.ArgumentNotNull(pathParameters, nameof(pathParameters));
		Guard.ArgumentNotNullOrWhitespace(pathParameters.DataSourceId, nameof(pathParameters.DataSourceId), "DataSourceId cannot be null or empty.");
		var endpoint = ApiEndpoints.DataSourcesApiUrls.Retrieve(pathParameters);
		return await _restClient.GetAsync<DataSource>(endpoint, cancellationToken: cancellationToken);
	}
}
