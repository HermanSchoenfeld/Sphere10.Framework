// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

[SuppressMessage("ReSharper", "ClassWithVirtualMembersNeverInherited.Global")]
[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class ListPropertyItem : IPropertyItemObject {
	[JsonProperty("results")]
	public IEnumerable<SimplePropertyItem> Results { get; set; }

	[JsonProperty("has_more")]
	public bool HasMore { get; set; }

	[JsonProperty("next_cursor")]
	public string NextCursor { get; set; }

	[JsonProperty("property_item")]
	public SimplePropertyItem PropertyItem { get; set; }

	public string Object => "list";

	public virtual string Type { get; set; }

	public string Id { get; set; }

	public string NextURL { get; set; }
}
