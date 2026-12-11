// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// A block as the private API stores it. Everything in a workspace is a block: a page, a paragraph, an image, the row of a database.
/// <see cref="Type"/> says which, <see cref="Properties"/> holds its text and values, <see cref="Format"/> its presentation and
/// <see cref="Content"/> the IDs of the blocks inside it.
/// </summary>
/// <remarks>
/// The official API does not expose <see cref="Version"/>, <see cref="Format"/>, <see cref="SpaceId"/> or times to the millisecond.
/// <see cref="Version"/> rises with every change of the record, which makes it the cheapest test for whether a block changed.
/// </remarks>
public class Block {

	/// <summary>The ID of the block.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The kind of block, one of the <see cref="BlockType"/> values.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The text and values of the block. The row of a database has one entry per column, keyed by the column's ID.</summary>
	[JsonProperty("properties")]
	public PropertyMap Properties { get; set; }

	/// <summary>How the block is presented, or null for a block without presentation settings.</summary>
	[JsonProperty("format")]
	public BlockFormat Format { get; set; }

	/// <summary>The IDs of the blocks inside this one, in order.</summary>
	[JsonProperty("content")]
	public string[] Content { get; set; }

	/// <summary>The workspace of the block.</summary>
	[JsonProperty("space_id")]
	public string SpaceId { get; set; }

	/// <summary>The ID of the record that holds the block.</summary>
	[JsonProperty("parent_id")]
	public string ParentId { get; set; }

	/// <summary>The table of the parent: <c>block</c>, <c>collection</c>, <c>space</c> or <c>team</c>.</summary>
	[JsonProperty("parent_table")]
	public string ParentTable { get; set; }

	/// <summary>The number of changes made to the record. It rises with each one and never falls.</summary>
	[JsonProperty("version")]
	public long Version { get; set; }

	/// <summary>When the block was created, in milliseconds since 1970 UTC.</summary>
	[JsonProperty("created_time")]
	public long CreatedTime { get; set; }

	/// <summary>When the block was last edited, in milliseconds since 1970 UTC.</summary>
	[JsonProperty("last_edited_time")]
	public long LastEditedTime { get; set; }

	/// <summary>False once the block is in the trash. A record that does not say is read as alive.</summary>
	[JsonProperty("alive")]
	public bool Alive { get; set; } = true;

	/// <summary>The table of the creator, usually <c>notion_user</c>.</summary>
	[JsonProperty("created_by_table")]
	public string CreatedByTable { get; set; }

	/// <summary>The ID of the creator.</summary>
	[JsonProperty("created_by_id")]
	public string CreatedById { get; set; }

	/// <summary>The table of the last editor, usually <c>notion_user</c>.</summary>
	[JsonProperty("last_edited_by_table")]
	public string LastEditedByTable { get; set; }

	/// <summary>The ID of the last editor.</summary>
	[JsonProperty("last_edited_by_id")]
	public string LastEditedById { get; set; }

	/// <summary>Who may do what with a page. Only pages carry permissions.</summary>
	[JsonProperty("permissions")]
	public BlockPermission[] Permissions { get; set; }

	/// <summary>The IDs of the files the block holds.</summary>
	[JsonProperty("file_ids")]
	public string[] FileIds { get; set; }

	/// <summary>The collection a database block shows. Newer blocks name it in <see cref="BlockFormat.CollectionPointer"/> instead.</summary>
	[JsonProperty("collection_id")]
	public string CollectionId { get; set; }

	/// <summary>The IDs of the views a database block offers, the first being the one shown.</summary>
	[JsonProperty("view_ids")]
	public string[] ViewIds { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }

	/// <summary>When the block was created, in UTC.</summary>
	[JsonIgnore]
	public DateTime CreatedOn => DateTimeOffset.FromUnixTimeMilliseconds(CreatedTime).UtcDateTime;

	/// <summary>When the block was last edited, in UTC and to the millisecond.</summary>
	[JsonIgnore]
	public DateTime LastEditedOn => DateTimeOffset.FromUnixTimeMilliseconds(LastEditedTime).UtcDateTime;

	/// <summary>Whether the block is a page, including the page of a database.</summary>
	[JsonIgnore]
	public bool IsPage => Type is BlockType.Page or BlockType.CollectionViewPage;

	/// <summary>Whether the block shows a database, inline or as a page.</summary>
	[JsonIgnore]
	public bool IsCollectionView => Type is BlockType.CollectionView or BlockType.CollectionViewPage;
}
