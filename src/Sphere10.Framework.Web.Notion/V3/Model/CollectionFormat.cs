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

/// <summary>How the pages of a database present their properties, which the official API does not expose.</summary>
public class CollectionFormat {

	/// <summary>Which properties a page of the database shows at its top, in order.</summary>
	[JsonProperty("collection_page_properties")]
	public CollectionViewProperty[] CollectionPageProperties { get; set; }

	/// <summary>When each property is shown on a page: <c>show</c>, <c>hide</c> or <c>hide_if_empty</c>.</summary>
	[JsonProperty("property_visibility")]
	public PropertyVisibility[] PropertyVisibility { get; set; }

	/// <summary>Whether linked views of the database hide its name.</summary>
	[JsonProperty("hide_linked_collection_name")]
	public bool? HideLinkedCollectionName { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
