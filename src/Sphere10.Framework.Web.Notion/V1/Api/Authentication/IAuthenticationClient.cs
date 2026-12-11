// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// The OAuth tokens of a public integration, which are created from an authorization and then refreshed, inspected and revoked.
/// Each call is signed with the ID and secret of the integration's OAuth client, which its request carries, instead of an access token.
/// </summary>
public interface IAuthenticationClient {

	/// <summary>Creates an access token that a third-party service uses to authenticate with Notion, from the code of a completed authorization.</summary>
	/// <param name="createTokenRequest">The code and the redirect address of the authorization, and the ID and secret of the OAuth client.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The access token, the refresh token and the workspace they are for.</returns>
	Task<CreateTokenResponse> CreateTokenAsync(CreateTokenRequest createTokenRequest, CancellationToken cancellationToken = default);

	/// <summary>Revokes an access token.</summary>
	/// <param name="revokeTokenRequest">The token, and the ID and secret of the OAuth client.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task RevokeTokenAsync(RevokeTokenRequest revokeTokenRequest, CancellationToken cancellationToken = default);

	/// <summary>Reads whether a token is active, its scope and when it was issued.</summary>
	/// <param name="introspectTokenRequest">The token, and the ID and secret of the OAuth client. All three are required.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The state of the token.</returns>
	Task<IntrospectTokenResponse> IntrospectTokenAsync(IntrospectTokenRequest introspectTokenRequest, CancellationToken cancellationToken = default);

	/// <summary>Refreshes an access token, which gives a new access token and a new refresh token.</summary>
	/// <param name="refreshTokenRequest">The refresh token, and the ID and secret of the OAuth client. All three are required.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The new tokens and the workspace they are for.</returns>
	Task<RefreshTokenResponse> RefreshTokenAsync(RefreshTokenRequest refreshTokenRequest, CancellationToken cancellationToken = default);
}
