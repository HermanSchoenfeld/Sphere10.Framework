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
///     Formula property value object.
/// </summary>
public class FormulaPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Formula;

	/// <summary>
	///     A formula described in the database's properties.
	/// </summary>
	[JsonProperty("formula")]
	public FormulaValue Formula { get; set; }
}

/// <summary>
///     Formula value object.
/// </summary>
public class FormulaValue {
	/// <summary>
	///     Formula value type
	/// </summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>
	///     String formula value.
	/// </summary>
	[JsonProperty("string")]
	public string String { get; set; }

	/// <summary>
	///     Number formula value.
	/// </summary>
	[JsonProperty("number")]
	public double? Number { get; set; }

	/// <summary>
	///     Boolean formula value.
	/// </summary>
	[JsonProperty("boolean")]
	public bool? Boolean { get; set; }

	/// <summary>
	///     Date formula value
	/// </summary>
	[JsonProperty("date")]
	public Date Date { get; set; }
}
