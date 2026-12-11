using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class BlocksClient {
	public async Task<RetrieveChildrenResponse> RetrieveChildrenAsync(
		BlockRetrieveChildrenRequest request,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.BlockId, nameof(request.BlockId));
		var url = ApiEndpoints.BlocksApiUrls.RetrieveChildren(request.BlockId);
		var queryParameters = (IBlockRetrieveChildrenQueryParameters)request;
		var queryParams = new Dictionary<string, string> {
			{ "start_cursor", queryParameters?.StartCursor },
			{ "page_size", queryParameters?.PageSize?.ToString() }
		};
		return await _client.GetAsync<RetrieveChildrenResponse>(
			url,
			queryParams,
			cancellationToken: cancellationToken
		);
	}
}
