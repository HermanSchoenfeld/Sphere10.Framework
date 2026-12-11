using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class AuthenticationClient {
	public async Task<CreateTokenResponse> CreateTokenAsync(
		CreateTokenRequest createTokenRequest,
		CancellationToken cancellationToken = default) {
		ICreateTokenBodyParameters body = createTokenRequest;
		IBasicAuthenticationParameters basicAuth = createTokenRequest;
		return await _client.PostAsync<CreateTokenResponse>(
			ApiEndpoints.AuthenticationUrls.CreateToken(),
			body,
			headers: HeaderHelpers.CreateBasicAuthHeaders(basicAuth),
			cancellationToken: cancellationToken
		);
	}
}
