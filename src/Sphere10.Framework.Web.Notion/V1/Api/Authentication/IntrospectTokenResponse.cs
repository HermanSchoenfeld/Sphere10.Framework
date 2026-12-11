// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The state of a token as Notion reports it.</summary>
public class IntrospectTokenResponse {

	/// <summary>Whether the token is active.</summary>
	[JsonProperty("active")]
	public bool IsActive { get; set; }

	/// <summary>The scope of the token.</summary>
	[JsonProperty("scope")]
	public string Scope { get; set; }

	/// <summary>When the token was issued, as the number Notion reports in its <c>iat</c> member.</summary>
	[JsonProperty("iat")]
	public long Iat { get; set; }
}
