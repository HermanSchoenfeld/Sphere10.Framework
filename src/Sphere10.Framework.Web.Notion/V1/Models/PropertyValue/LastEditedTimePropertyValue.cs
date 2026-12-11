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
///     Last edited time property value object.
/// </summary>
public class LastEditedTimePropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.LastEditedTime;

	/// <summary>
	///     The date and time when this page was last updated.
	/// </summary>
	[JsonProperty("last_edited_time")]
	public string LastEditedTime { get; set; }
}
