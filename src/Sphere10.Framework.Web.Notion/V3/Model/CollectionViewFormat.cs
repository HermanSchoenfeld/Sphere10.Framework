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
/// How a view presents the rows of a database. One type serves every layout, so only the members of the view's layout are set.
/// </summary>
public class CollectionViewFormat {

	/// <summary>Whether a table view wraps the text of its cells.</summary>
	[JsonProperty("table_wrap")]
	public bool? TableWrap { get; set; }

	/// <summary>The columns of a table view, in order.</summary>
	[JsonProperty("table_properties")]
	public CollectionViewProperty[] TableProperties { get; set; }

	/// <summary>The properties a list view shows on each row.</summary>
	[JsonProperty("list_properties")]
	public CollectionViewProperty[] ListProperties { get; set; }

	/// <summary>The properties a gallery view shows on each card.</summary>
	[JsonProperty("gallery_properties")]
	public CollectionViewProperty[] GalleryProperties { get; set; }

	/// <summary>The image of a gallery view's cards.</summary>
	[JsonProperty("gallery_cover")]
	public CollectionCardCover GalleryCover { get; set; }

	/// <summary>The size of a gallery view's cards: <c>small</c>, <c>medium</c> or <c>large</c>.</summary>
	[JsonProperty("gallery_cover_size")]
	public string GalleryCoverSize { get; set; }

	/// <summary>How a gallery view fits the image to the card: <c>cover</c> or <c>contain</c>.</summary>
	[JsonProperty("gallery_cover_aspect")]
	public string GalleryCoverAspect { get; set; }

	/// <summary>The properties a board view shows on each card.</summary>
	[JsonProperty("board_properties")]
	public CollectionViewProperty[] BoardProperties { get; set; }

	/// <summary>The image of a board view's cards.</summary>
	[JsonProperty("board_cover")]
	public CollectionCardCover BoardCover { get; set; }

	/// <summary>The size of a board view's cards: <c>small</c>, <c>medium</c> or <c>large</c>.</summary>
	[JsonProperty("board_cover_size")]
	public string BoardCoverSize { get; set; }

	/// <summary>How a board view fits the image to the card: <c>cover</c> or <c>contain</c>.</summary>
	[JsonProperty("board_cover_aspect")]
	public string BoardCoverAspect { get; set; }

	/// <summary>The columns of a board view, each a value of the column the board is grouped by, as Notion stores them.</summary>
	[JsonProperty("board_columns")]
	public JArray BoardColumns { get; set; }

	/// <summary>
	/// The columns of a board view as newer boards store them, which replaces <see cref="BoardColumns"/> when present.
	/// <see cref="CollectionView.GetGroups"/> reads whichever the view holds.
	/// </summary>
	[JsonProperty("board_groups2")]
	public JArray BoardGroups { get; set; }

	/// <summary>The grouping of a board view, as Notion stores it.</summary>
	[JsonProperty("board_columns_by")]
	public JToken BoardColumnsBy { get; set; }

	/// <summary>The groups of a grouped view other than a board, as Notion stores them.</summary>
	[JsonProperty("collection_groups")]
	public JArray CollectionGroups { get; set; }

	/// <summary>The grouping of a view other than a board, as Notion stores it.</summary>
	[JsonProperty("collection_group_by")]
	public JToken CollectionGroupBy { get; set; }

	/// <summary>The quick filters of the view, as Notion stores them.</summary>
	[JsonProperty("property_filters")]
	public JArray PropertyFilters { get; set; }

	/// <summary>The collection the view shows, which a linked view names here.</summary>
	[JsonProperty("collection_pointer")]
	public RecordPointer CollectionPointer { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
