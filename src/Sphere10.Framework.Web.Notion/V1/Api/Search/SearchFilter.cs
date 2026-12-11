// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Limits a search to one kind of object. It is written as the kind under <c>value</c> beside the fixed <c>property</c> it applies to.</summary>
public class SearchFilter {

	/// <summary>The kind of object the search returns, written as <c>page</c> or <c>data_source</c>.</summary>
	[JsonConverter(typeof(StringEnumConverter))]
	public SearchObjectType Value { get; set; }

	/// <summary>The property the filter applies to. Notion supports <c>object</c> alone.</summary>
	public string Property => "object";
}
