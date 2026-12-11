// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names the refresh token that <see cref="IAuthenticationClient.RefreshTokenAsync"/> exchanges for new tokens.</summary>
public class RefreshTokenRequest {

	/// <summary>The kind of grant, which is <c>refresh_token</c>.</summary>
	[JsonProperty("grant_type")]
	public string GrantType { get; set; } = "refresh_token";

	/// <summary>The refresh token, which Notion generated together with the access token it refreshes.</summary>
	[JsonProperty("refresh_token")]
	public string RefreshToken { get; set; }

	/// <summary>The ID of the OAuth client. It signs the call and stays out of the body.</summary>
	[JsonIgnore]
	public string ClientId { get; set; }

	/// <summary>The secret of the OAuth client. It signs the call and stays out of the body.</summary>
	[JsonIgnore]
	public string ClientSecret { get; set; }
}
