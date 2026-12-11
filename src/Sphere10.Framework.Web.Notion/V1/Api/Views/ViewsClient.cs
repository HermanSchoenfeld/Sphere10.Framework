namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class ViewsClient : IViewsClient {
	private readonly IRestClient _restClient;

	public ViewsClient(IRestClient restClient) => _restClient = restClient;
}
