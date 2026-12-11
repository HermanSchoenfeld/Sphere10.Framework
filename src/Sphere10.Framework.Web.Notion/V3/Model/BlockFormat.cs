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
/// How a block is presented. One type serves every kind of block, so only the members that apply to a block's kind are set: a page
/// has its width, font, cover and icon here, media its size and alignment, a column its share of the width.
/// </summary>
public class BlockFormat {

	/// <summary>Whether a page uses the full width of the window.</summary>
	[JsonProperty("page_full_width")]
	public bool? PageFullWidth { get; set; }

	/// <summary>Whether a page is shown in small text.</summary>
	[JsonProperty("page_small_text")]
	public bool? PageSmallText { get; set; }

	/// <summary>The font of a page: <c>serif</c>, <c>mono</c>, or null for the default.</summary>
	[JsonProperty("page_font")]
	public string PageFont { get; set; }

	/// <summary>The address of a page's cover image.</summary>
	[JsonProperty("page_cover")]
	public string PageCover { get; set; }

	/// <summary>Where the cover is cut vertically, from 0 (top) to 1 (bottom).</summary>
	[JsonProperty("page_cover_position")]
	public double? PageCoverPosition { get; set; }

	/// <summary>Where the cover is cut when the page is shown as a card.</summary>
	[JsonProperty("card_cover_position")]
	public double? CardCoverPosition { get; set; }

	/// <summary>The icon of a page or callout: an emoji or the address of an image.</summary>
	[JsonProperty("page_icon")]
	public string PageIcon { get; set; }

	/// <summary>Whether the block is locked against editing.</summary>
	[JsonProperty("block_locked")]
	public bool? BlockLocked { get; set; }

	/// <summary>The ID of the user who locked the block.</summary>
	[JsonProperty("block_locked_by")]
	public string BlockLockedBy { get; set; }

	/// <summary>The colour of the block's text or background, such as <c>blue</c> or <c>blue_background</c>.</summary>
	[JsonProperty("block_color")]
	public string BlockColor { get; set; }

	/// <summary>How media is aligned: <c>left</c>, <c>center</c> or <c>right</c>.</summary>
	[JsonProperty("block_alignment")]
	public string BlockAlignment { get; set; }

	/// <summary>The width of media in pixels.</summary>
	[JsonProperty("block_width")]
	public double? BlockWidth { get; set; }

	/// <summary>The height of media in pixels.</summary>
	[JsonProperty("block_height")]
	public double? BlockHeight { get; set; }

	/// <summary>The height of media divided by its width.</summary>
	[JsonProperty("block_aspect_ratio")]
	public double? BlockAspectRatio { get; set; }

	/// <summary>Whether media spans the full width of the window.</summary>
	[JsonProperty("block_full_width")]
	public bool? BlockFullWidth { get; set; }

	/// <summary>Whether media spans the width of the page's text.</summary>
	[JsonProperty("block_page_width")]
	public bool? BlockPageWidth { get; set; }

	/// <summary>Whether media keeps its proportions when resized.</summary>
	[JsonProperty("block_preserve_scale")]
	public bool? BlockPreserveScale { get; set; }

	/// <summary>The address media is shown from, which can differ from the address the author entered.</summary>
	[JsonProperty("display_source")]
	public string DisplaySource { get; set; }

	/// <summary>The icon of the site a bookmark points to.</summary>
	[JsonProperty("bookmark_icon")]
	public string BookmarkIcon { get; set; }

	/// <summary>The preview image of the page a bookmark points to.</summary>
	[JsonProperty("bookmark_cover")]
	public string BookmarkCover { get; set; }

	/// <summary>The share of the width a column takes, where the columns of a list add up to their count.</summary>
	[JsonProperty("column_ratio")]
	public double? ColumnRatio { get; set; }

	/// <summary>Whether a heading folds its content like a toggle.</summary>
	[JsonProperty("toggleable")]
	public bool? Toggleable { get; set; }

	/// <summary>Whether a code block wraps long lines.</summary>
	[JsonProperty("code_wrap")]
	public bool? CodeWrap { get; set; }

	/// <summary>The number a numbered list starts from.</summary>
	[JsonProperty("list_start_index")]
	public int? ListStartIndex { get; set; }

	/// <summary>The style of a list's markers, such as <c>disc</c>, <c>numbers</c> or <c>letters</c>.</summary>
	[JsonProperty("list_format")]
	public string ListFormat { get; set; }

	/// <summary>The collection a database block shows.</summary>
	[JsonProperty("collection_pointer")]
	public RecordPointer CollectionPointer { get; set; }

	/// <summary>Whether an inline database hides its title.</summary>
	[JsonProperty("hide_inline_collection_name")]
	public bool? HideInlineCollectionName { get; set; }

	/// <summary>The page a link block points to.</summary>
	[JsonProperty("alias_pointer")]
	public RecordPointer AliasPointer { get; set; }

	/// <summary>The synced block a mirror shows.</summary>
	[JsonProperty("transclusion_reference_pointer")]
	public RecordPointer TransclusionReferencePointer { get; set; }

	/// <summary>The block this one was copied from.</summary>
	[JsonProperty("copied_from_pointer")]
	public RecordPointer CopiedFromPointer { get; set; }

	/// <summary>The IDs of a simple table's columns, in order.</summary>
	[JsonProperty("table_block_column_order")]
	public string[] TableBlockColumnOrder { get; set; }

	/// <summary>Whether the first row of a simple table is a header.</summary>
	[JsonProperty("table_block_column_header")]
	public bool? TableBlockColumnHeader { get; set; }

	/// <summary>Whether the first column of a simple table is a header.</summary>
	[JsonProperty("table_block_row_header")]
	public bool? TableBlockRowHeader { get; set; }

	/// <summary>The width and colour of a simple table's columns, by column ID.</summary>
	[JsonProperty("table_block_column_format")]
	public Dictionary<string, TableColumnFormat> TableBlockColumnFormat { get; set; }

	/// <summary>The site an embedded external object comes from.</summary>
	[JsonProperty("domain")]
	public string Domain { get; set; }

	/// <summary>The address of an embedded external object.</summary>
	[JsonProperty("original_url")]
	public string OriginalUrl { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
