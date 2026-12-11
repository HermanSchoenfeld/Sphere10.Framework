namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class EmojisClient : IEmojisClient {
	private readonly IRestClient _restClient;

	public EmojisClient(IRestClient restClient) => _restClient = restClient;
}
