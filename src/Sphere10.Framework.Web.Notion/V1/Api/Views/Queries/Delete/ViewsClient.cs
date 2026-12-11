using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class ViewsClient {
	public async Task<DeletedViewQueryResponse> DeleteQueryAsync(
		DeleteViewQueryRequest request,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.ViewId, nameof(request.ViewId), "ViewId cannot be null or empty.");
		Guard.ArgumentNotNullOrWhitespace(request.QueryId, nameof(request.QueryId), "QueryId cannot be null or empty.");
		var endpoint = ApiEndpoints.ViewsApiUrls.DeleteQuery(request.ViewId, request.QueryId);
		return await _restClient.DeleteAsync<DeletedViewQueryResponse>(endpoint, cancellationToken: cancellationToken);
	}
}
