// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Where the image of the cards of a gallery or board comes from.</summary>
public class ViewCover {

	/// <summary>
	/// The source: <c>page_cover</c> for the cover of the page, <c>page_content</c> or <c>page_content_first</c> for the first image
	/// in its content, and <c>property</c> for a files property.
	/// </summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The ID of the files property, when the source is a property.</summary>
	[JsonProperty("property_id")]
	public string PropertyId { get; set; }
}
