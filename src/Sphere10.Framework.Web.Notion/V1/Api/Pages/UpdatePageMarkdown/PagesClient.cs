using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public partial class PagesClient {
	/// <inheritdoc />
	public async Task<PageMarkdownResponse> UpdateMarkdownAsync(
		string pageId,
		UpdatePageMarkdownBody body,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(pageId, nameof(pageId));
		Guard.ArgumentNotNull(body, nameof(body));
		var url = ApiEndpoints.PagesApiUrls.UpdateMarkdown(pageId);
		return await _client.PatchAsync<PageMarkdownResponse>(url, body, cancellationToken: cancellationToken);
	}
}
