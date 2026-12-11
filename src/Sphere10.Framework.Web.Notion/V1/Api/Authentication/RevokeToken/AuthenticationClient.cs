using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class AuthenticationClient {
	public async Task RevokeTokenAsync(
		RevokeTokenRequest revokeTokenRequest,
		CancellationToken cancellationToken = default) {
		IRevokeTokenBodyParameters body = revokeTokenRequest;
		IBasicAuthenticationParameters basicAuth = revokeTokenRequest;
		await _client.PostAsync<RevokeTokenResponse>(
			ApiEndpoints.AuthenticationUrls.RevokeToken(),
			body,
			headers: HeaderHelpers.CreateBasicAuthHeaders(basicAuth),
			cancellationToken: cancellationToken
		);
	}
}
