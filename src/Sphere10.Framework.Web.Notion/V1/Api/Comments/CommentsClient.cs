namespace Sphere10.Framework.Web.Notion.V1;

public partial class CommentsClient : ICommentsClient {
	private readonly IRestClient _client;

	public CommentsClient(IRestClient restClient) => _client = restClient;
}
