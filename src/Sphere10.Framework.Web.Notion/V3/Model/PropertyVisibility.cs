// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>When a page of a database shows one of its properties.</summary>
public class PropertyVisibility {

	/// <summary>The ID of the column.</summary>
	[JsonProperty("property")]
	public string Property { get; set; }

	/// <summary>The rule: <c>show</c>, <c>hide</c> or <c>hide_if_empty</c>.</summary>
	[JsonProperty("visibility")]
	public string Visibility { get; set; }
}
