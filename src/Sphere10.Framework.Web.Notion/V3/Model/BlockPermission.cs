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
/// <remarks>
/// Notion names the role of most rules, and gives the role of an integration's rule (<c>bot_permission</c>) as the capabilities it
/// grants. Both arrive in the member <c>role</c>; a name is read into <see cref="Role"/> and capabilities into <see cref="Capabilities"/>.
/// </remarks>
public class BlockPermission {

	/// <summary>What the rule allows, when Notion names it: <c>editor</c>, <c>reader</c>, <c>read_and_write</c>, <c>comment_only</c> or <c>none</c>.</summary>
	[JsonIgnore]
	public string Role { get; set; }

	/// <summary>
	/// What an integration's rule allows, when Notion gives the role as capabilities, such as <c>read_content</c>, <c>insert_content</c>,
	/// <c>update_content</c>, <c>read_comment</c> and <c>insert_comment</c>.
	/// </summary>
	[JsonIgnore]
	public IDictionary<string, bool> Capabilities { get; set; }

	/// <summary>Who the rule applies to, such as <c>user_permission</c>, <c>space_permission</c> or <c>public_permission</c>.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The members Notion sent that this type does not name, such as the user of a user rule.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }

	// The member role as Notion sends it, a name or an object of capabilities, written back in the form it was read.
	[JsonProperty("role")]
	private JToken RoleToken {
		get => Capabilities != null ? JObject.FromObject(Capabilities) : Role;
		set {
			Role = value?.Type == JTokenType.String ? (string)value : null;
			Capabilities = value is JObject capabilities ? capabilities.ToObject<Dictionary<string, bool>>() : null;
		}
	}
}
