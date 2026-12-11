using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public partial class PagesClient {
	public async Task<Page> MoveAsync(
		MovePageRequest request,
		CancellationToken cancellationToken = default
	) {
		Guard.ArgumentNotNull(request, nameof(request));
		var url = ApiEndpoints.PagesApiUrls.Move(request.PageId);
		var body = MovePageBodyParameters.FromRequest(request);
		return await _client.PatchAsync<Page>(url, body, cancellationToken: cancellationToken);
	}
}
