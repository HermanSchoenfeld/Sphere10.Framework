using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class ViewsClient {
	public async Task<View> RetrieveAsync(
		string viewId,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNullOrWhitespace(viewId, nameof(viewId), "viewId cannot be null or empty.");
		var endpoint = ApiEndpoints.ViewsApiUrls.Retrieve(viewId);
		return await _restClient.GetAsync<View>(endpoint, cancellationToken: cancellationToken);
	}
}
