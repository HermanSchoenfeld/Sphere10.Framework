// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     Title property value object.
/// </summary>
public class TitlePropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Title;

	/// <summary>
	///     An array of rich text objects
	/// </summary>
	[JsonProperty("title")]
	public List<RichTextBase> Title { get; set; }
}
