using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class AuthenticationClient {
	public async Task<RefreshTokenResponse> RefreshTokenAsync(
		RefreshTokenRequest refreshTokenRequest,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(refreshTokenRequest, nameof(refreshTokenRequest));
		IRefreshTokenBodyParameters body = refreshTokenRequest;
		Guard.ArgumentNotNullOrWhitespace(body.RefreshToken, nameof(body.RefreshToken), "RefreshToken is required.");
		IBasicAuthenticationParameters basicAuth = refreshTokenRequest;
		BasicAuthParamValidator.Validate(basicAuth);
		var response = await _client.PostAsync<RefreshTokenResponse>(
			ApiEndpoints.AuthenticationUrls.RefreshToken(),
			body,
			headers: HeaderHelpers.CreateBasicAuthHeaders(basicAuth),
			cancellationToken: cancellationToken
		);
		return response;
	}
}
