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

/// <summary>The value that the rows of one group of a view share.</summary>
public class CollectionViewGroupValue {

	/// <summary>The type of the column the view is grouped by, such as <c>select</c>, <c>status</c> or <c>checkbox</c>.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>
	/// The value as Notion stores it: the name of an option as text, or an object for a range of dates or numbers. Null is the group
	/// of the rows that have no value.
	/// </summary>
	[JsonProperty("value")]
	public JToken Value { get; set; }

	/// <summary>The value as text, or null when it is absent or is not a single text, number or flag.</summary>
	[JsonIgnore]
	public string Text => Value is JValue { Value: not null } single ? single.ToString() : null;

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
