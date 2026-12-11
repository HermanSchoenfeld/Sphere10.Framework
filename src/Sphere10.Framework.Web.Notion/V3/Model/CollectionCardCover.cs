// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>What the cards of a gallery or board view show as their image.</summary>
public class CollectionCardCover {

	/// <summary>The source of the image: <c>page_cover</c>, <c>page_content</c>, <c>page_content_first</c>, <c>property</c>, <c>file</c> or <c>none</c>.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The ID of the file column the image comes from, for the <c>property</c> source.</summary>
	[JsonProperty("property")]
	public string Property { get; set; }
}
