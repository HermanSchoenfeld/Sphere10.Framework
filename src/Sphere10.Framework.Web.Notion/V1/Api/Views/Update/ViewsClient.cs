using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class ViewsClient {
	public async Task<View> UpdateAsync(
		UpdateViewRequest request,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.ViewId, nameof(request.ViewId), "ViewId cannot be null or empty.");
		var endpoint = ApiEndpoints.ViewsApiUrls.Update(request.ViewId);
		return await _restClient.PatchAsync<View>(
			endpoint,
			request,
			cancellationToken: cancellationToken
		);
	}
}
