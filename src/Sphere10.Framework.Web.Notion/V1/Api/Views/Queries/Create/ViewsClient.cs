using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class ViewsClient {
	public async Task<ViewQueryResponse> CreateQueryAsync(
		CreateViewQueryRequest request,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.ViewId, nameof(request.ViewId), "ViewId cannot be null or empty.");
		var endpoint = ApiEndpoints.ViewsApiUrls.CreateQuery(request.ViewId);
		return await _restClient.PostAsync<ViewQueryResponse>(
			endpoint,
			request,
			cancellationToken: cancellationToken
		);
	}
}
