// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Sends the OAuth token calls of the Notion API through a REST client. Each call is signed with the ID and secret of the OAuth client
/// in place of the token the REST client signs its other requests with.
/// </summary>
public sealed class AuthenticationClient : IAuthenticationClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the OAuth token endpoints.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public AuthenticationClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<CreateTokenResponse> CreateTokenAsync(CreateTokenRequest createTokenRequest, CancellationToken cancellationToken = default) {
		// The request is the body, without the client's ID and secret, which sign the call instead.
		Guard.ArgumentNotNull(createTokenRequest, nameof(createTokenRequest));
		return _client.PostAsync<CreateTokenResponse>(
			"/v1/oauth/token",
			createTokenRequest,
			headers: CreateBasicAuthenticationHeaders(createTokenRequest.ClientId, createTokenRequest.ClientSecret),
			cancellationToken: cancellationToken
		);
	}

	/// <inheritdoc />
	public Task RevokeTokenAsync(RevokeTokenRequest revokeTokenRequest, CancellationToken cancellationToken = default) {
		// The request is the body, without the client's ID and secret, which sign the call instead. Notion's reply holds nothing.
		Guard.ArgumentNotNull(revokeTokenRequest, nameof(revokeTokenRequest));
		return _client.PostAsync<RevokeTokenResponse>(
			"/v1/oauth/revoke",
			revokeTokenRequest,
			headers: CreateBasicAuthenticationHeaders(revokeTokenRequest.ClientId, revokeTokenRequest.ClientSecret),
			cancellationToken: cancellationToken
		);
	}

	/// <inheritdoc />
	public Task<IntrospectTokenResponse> IntrospectTokenAsync(IntrospectTokenRequest introspectTokenRequest, CancellationToken cancellationToken = default) {
		// The call needs the token and the client's ID and secret.
		Guard.ArgumentNotNull(introspectTokenRequest, nameof(introspectTokenRequest));
		Guard.ArgumentNotNullOrWhitespace(introspectTokenRequest.Token, nameof(introspectTokenRequest.Token), "Token must be provided.");
		Guard.ArgumentNotNullOrWhitespace(introspectTokenRequest.ClientId, nameof(introspectTokenRequest.ClientId), "ClientId must be provided.");
		Guard.ArgumentNotNullOrWhitespace(introspectTokenRequest.ClientSecret, nameof(introspectTokenRequest.ClientSecret), "ClientSecret must be provided.");

		// The request is the body, without the client's ID and secret, which sign the call instead.
		return _client.PostAsync<IntrospectTokenResponse>(
			"/v1/oauth/introspect",
			introspectTokenRequest,
			headers: CreateBasicAuthenticationHeaders(introspectTokenRequest.ClientId, introspectTokenRequest.ClientSecret),
			cancellationToken: cancellationToken
		);
	}

	/// <inheritdoc />
	public Task<RefreshTokenResponse> RefreshTokenAsync(RefreshTokenRequest refreshTokenRequest, CancellationToken cancellationToken = default) {
		// The call needs the refresh token and the client's ID and secret.
		Guard.ArgumentNotNull(refreshTokenRequest, nameof(refreshTokenRequest));
		Guard.ArgumentNotNullOrWhitespace(refreshTokenRequest.RefreshToken, nameof(refreshTokenRequest.RefreshToken), "RefreshToken is required.");
		Guard.ArgumentNotNullOrWhitespace(refreshTokenRequest.ClientId, nameof(refreshTokenRequest.ClientId), "ClientId must be provided.");
		Guard.ArgumentNotNullOrWhitespace(refreshTokenRequest.ClientSecret, nameof(refreshTokenRequest.ClientSecret), "ClientSecret must be provided.");

		// The request is the body, without the client's ID and secret, which sign the call instead.
		return _client.PostAsync<RefreshTokenResponse>(
			"/v1/oauth/token",
			refreshTokenRequest,
			headers: CreateBasicAuthenticationHeaders(refreshTokenRequest.ClientId, refreshTokenRequest.ClientSecret),
			cancellationToken: cancellationToken
		);
	}

	/// <summary>
	/// Makes the headers of a call that an OAuth client signs with its ID and secret. The <c>Authorization</c> header of HTTP basic
	/// authentication replaces the bearer token of the REST client for that call.
	/// </summary>
	/// <param name="clientId">The ID of the OAuth client.</param>
	/// <param name="clientSecret">The secret of the OAuth client.</param>
	/// <returns>The <c>Authorization</c> header that carries the ID and the secret.</returns>
	private static IDictionary<string, string> CreateBasicAuthenticationHeaders(string clientId, string clientSecret)
		=> new Dictionary<string, string> {
			["Authorization"] = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{clientSecret}"))
		};
}
