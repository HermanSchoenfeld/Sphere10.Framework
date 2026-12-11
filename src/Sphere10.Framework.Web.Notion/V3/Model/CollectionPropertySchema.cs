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

/// <summary>One column of a database: its name, its type and what the type needs.</summary>
public class CollectionPropertySchema {

	/// <summary>The name the column shows.</summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>
	/// The type of the column, such as <c>title</c>, <c>text</c>, <c>number</c>, <c>select</c>, <c>multi_select</c>, <c>status</c>,
	/// <c>date</c>, <c>person</c>, <c>file</c>, <c>checkbox</c>, <c>url</c>, <c>formula</c>, <c>relation</c> or <c>rollup</c>.
	/// </summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The choices of a select, multi-select or status column.</summary>
	[JsonProperty("options")]
	public SelectOption[] Options { get; set; }

	/// <summary>How a number column shows its values, such as <c>percent</c> or <c>dollar</c>.</summary>
	[JsonProperty("number_format")]
	public string NumberFormat { get; set; }

	/// <summary>The expression of a formula column, as the tree Notion stores.</summary>
	[JsonProperty("formula")]
	public JToken Formula { get; set; }

	/// <summary>The collection a relation column points to.</summary>
	[JsonProperty("collection_id")]
	public string CollectionId { get; set; }

	/// <summary>The column of the other collection that mirrors a relation.</summary>
	[JsonProperty("property")]
	public string Property { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
