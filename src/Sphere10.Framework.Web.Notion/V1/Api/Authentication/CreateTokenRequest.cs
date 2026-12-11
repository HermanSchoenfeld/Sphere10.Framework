// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Describes the access token that <see cref="IAuthenticationClient.CreateTokenAsync"/> creates from the code of a completed OAuth
/// authorization.
/// </summary>
public class CreateTokenRequest {

	/// <summary>The kind of grant, which is always <c>authorization_code</c>.</summary>
	[JsonProperty("grant_type")]
	public string GrantType => "authorization_code";

	/// <summary>The unique code that Notion generated for the integration when the user started the OAuth flow.</summary>
	[JsonProperty("code")]
	public string Code { get; set; }

	/// <summary>
	/// The redirect address given in the integration's authorization settings. It is required in most cases, and left null only when
	/// the authorization address that users followed had no <c>redirect_uri</c> parameter.
	/// </summary>
	[JsonProperty("redirect_uri")]
	public string RedirectUri { get; set; }

	/// <summary>The external account of the authorization, or null for none.</summary>
	[JsonProperty("external_account")]
	public ExternalAccount ExternalAccount { get; set; }

	/// <summary>The ID of the OAuth client. It signs the call and stays out of the body.</summary>
	[JsonIgnore]
	public string ClientId { get; set; }

	/// <summary>The secret of the OAuth client. It signs the call and stays out of the body.</summary>
	[JsonIgnore]
	public string ClientSecret { get; set; }
}
