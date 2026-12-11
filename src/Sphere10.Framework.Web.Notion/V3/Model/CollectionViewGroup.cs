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

/// <summary>
/// One group of a grouped view, or one column of a board, as its author arranged it. A view lists its groups in the order it shows
/// them. Read them through <see cref="CollectionView.GetGroups"/>.
/// </summary>
public class CollectionViewGroup {

	/// <summary>The ID of the column the view is grouped by.</summary>
	[JsonProperty("property")]
	public string Property { get; set; }

	/// <summary>Whether the author hid the group.</summary>
	[JsonProperty("hidden")]
	public bool Hidden { get; set; }

	/// <summary>The value the rows of the group share.</summary>
	[JsonProperty("value")]
	public CollectionViewGroupValue Value { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
