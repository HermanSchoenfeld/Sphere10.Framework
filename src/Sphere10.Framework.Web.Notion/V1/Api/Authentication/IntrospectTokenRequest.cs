// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names the token whose state <see cref="IAuthenticationClient.IntrospectTokenAsync"/> reads.</summary>
public class IntrospectTokenRequest {

	/// <summary>The access token to look up.</summary>
	[JsonProperty("token")]
	public string Token { get; set; }

	/// <summary>The ID of the OAuth client. It signs the call and stays out of the body.</summary>
	[JsonIgnore]
	public string ClientId { get; set; }

	/// <summary>The secret of the OAuth client. It signs the call and stays out of the body.</summary>
	[JsonIgnore]
	public string ClientSecret { get; set; }
}
