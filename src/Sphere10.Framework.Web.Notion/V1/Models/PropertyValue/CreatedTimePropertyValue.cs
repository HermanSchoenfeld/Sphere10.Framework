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
///     Created time property value object.
/// </summary>
public class CreatedTimePropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.CreatedTime;

	/// <summary>
	///     The date and time when this page was created.
	/// </summary>
	[JsonProperty("created_time")]
	public string CreatedTime { get; set; }
}
