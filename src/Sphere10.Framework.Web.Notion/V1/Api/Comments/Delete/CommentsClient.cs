using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public partial class CommentsClient {
	public async Task DeleteAsync(
		string commentId,
		CancellationToken cancellationToken = default) {
		await _client.DeleteAsync(
			ApiEndpoints.CommentsApiUrls.Delete(commentId),
			cancellationToken: cancellationToken
		);
	}
}
