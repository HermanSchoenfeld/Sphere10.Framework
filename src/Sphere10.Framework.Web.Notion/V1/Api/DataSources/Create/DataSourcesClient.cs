using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class DataSourcesClient {
	public async Task<DataSource> CreateAsync(
		CreateDataSourceRequest request,
		CancellationToken cancellationToken = default) {
		var endpoint = ApiEndpoints.DataSourcesApiUrls.CreateDataSource();
		Guard.ArgumentNotNull(request, nameof(request));
		ICreateDataSourceBodyParameters body = request;
		Guard.ArgumentNotNull(body.Parent, nameof(body.Parent));
		if (body.Parent is DatabaseParentRequest dbParentRequest)
			Guard.ArgumentNotNullOrWhitespace(dbParentRequest.DatabaseId, nameof(request.Parent), "DatabaseId in Parent cannot be null or empty when Parent is of type DatabaseParentRequest.");
		Guard.Argument(body.Properties != null, nameof(body.Properties), "Properties cannot be null or empty.");
		return await _restClient.PostAsync<DataSource>(
			endpoint,
			body,
			cancellationToken: cancellationToken
		);
	}
}
