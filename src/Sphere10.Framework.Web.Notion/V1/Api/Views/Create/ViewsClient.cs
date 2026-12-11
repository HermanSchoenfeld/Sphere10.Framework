using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class ViewsClient {
	public async Task<View> CreateAsync(
		CreateViewRequest request,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(request, nameof(request));
		var endpoint = ApiEndpoints.ViewsApiUrls.Create();
		return await _restClient.PostAsync<View>(
			endpoint,
			request,
			cancellationToken: cancellationToken
		);
	}
}
