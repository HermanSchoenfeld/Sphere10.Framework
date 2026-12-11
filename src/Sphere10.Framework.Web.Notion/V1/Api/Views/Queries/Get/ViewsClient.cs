using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class ViewsClient {
	public async Task<PaginatedList<PageReference>> GetQueryResultsAsync(
		GetViewQueryResultsRequest request,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.ViewId, nameof(request.ViewId), "ViewId cannot be null or empty.");
		Guard.ArgumentNotNullOrWhitespace(request.QueryId, nameof(request.QueryId), "QueryId cannot be null or empty.");
		var endpoint = ApiEndpoints.ViewsApiUrls.GetQueryResults(request.ViewId, request.QueryId);
		var queryParams = new Dictionary<string, string>();
		if (!string.IsNullOrEmpty(request.StartCursor))
			queryParams["start_cursor"] = request.StartCursor;
		if (request.PageSize.HasValue)
			queryParams["page_size"] = request.PageSize.Value.ToString();
		return await _restClient.GetAsync<PaginatedList<PageReference>>(
			endpoint,
			queryParams: queryParams,
			cancellationToken: cancellationToken
		);
	}
}
