using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class BlocksClient {
	public async Task<AppendChildrenResponse> AppendChildrenAsync(
		BlockAppendChildrenRequest request,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.BlockId, nameof(request.BlockId));
		var url = ApiEndpoints.BlocksApiUrls.AppendChildren(request.BlockId);
		var body = new BlockAppendChildrenBodyParameters(request);
		return await _client.PatchAsync<AppendChildrenResponse>(url, body, cancellationToken: cancellationToken);
	}
}
