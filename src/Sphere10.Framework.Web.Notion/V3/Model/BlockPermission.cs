// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>One rule of a page's sharing: who it applies to and what they may do.</summary>
public class BlockPermission {

	/// <summary>What the rule allows: <c>editor</c>, <c>reader</c>, <c>read_and_write</c>, <c>comment_only</c> or <c>none</c>.</summary>
	[JsonProperty("role")]
	public string Role { get; set; }

	/// <summary>Who the rule applies to, such as <c>user_permission</c>, <c>space_permission</c> or <c>public_permission</c>.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The members Notion sent that this type does not name, such as the user of a user rule.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
