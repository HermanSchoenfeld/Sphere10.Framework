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
///     Unique Id property value object.
/// </summary>
public class UniqueIdPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.UniqueId;

	/// <summary>
	///     Unique Id property of database item
	/// </summary>
	[JsonProperty("unique_id")]
	public UniqueIdValue UniqueId { get; set; }
}

public class UniqueIdValue {
	[JsonProperty("prefix")]
	public string Prefix { get; set; }

	[JsonProperty("number")]
	public double? Number { get; set; }
}
