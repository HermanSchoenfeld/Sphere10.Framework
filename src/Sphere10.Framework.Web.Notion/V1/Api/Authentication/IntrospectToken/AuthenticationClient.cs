using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class AuthenticationClient {
	public async Task<IntrospectTokenResponse> IntrospectTokenAsync(
		IntrospectTokenRequest introspectTokenRequest,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(introspectTokenRequest, nameof(introspectTokenRequest));
		IIntrospectTokenBodyParameters body = introspectTokenRequest;
		IBasicAuthenticationParameters basicAuth = introspectTokenRequest;
		Guard.ArgumentNotNullOrWhitespace(body.Token, nameof(body.Token), "Token must be provided.");
		BasicAuthParamValidator.Validate(basicAuth);
		return await _client.PostAsync<IntrospectTokenResponse>(
			ApiEndpoints.AuthenticationUrls.IntrospectToken(),
			body,
			headers: HeaderHelpers.CreateBasicAuthHeaders(basicAuth),
			cancellationToken: cancellationToken
		);
	}
}
