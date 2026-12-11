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
///     Number formula property value object.
/// </summary>
public class NumberPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Number;

	/// <summary>
	///     Value of number
	/// </summary>
	[JsonProperty("number", NullValueHandling = NullValueHandling.Include)]
	public double? Number { get; set; }
}
