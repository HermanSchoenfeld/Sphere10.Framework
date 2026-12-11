namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class AuthenticationClient : IAuthenticationClient {
	private readonly IRestClient _client;

	public AuthenticationClient(IRestClient restClient) => _client = restClient;
}
