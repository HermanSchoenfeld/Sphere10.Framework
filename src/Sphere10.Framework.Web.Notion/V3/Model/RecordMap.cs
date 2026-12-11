// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// The records a call of the private API returned, each table keyed by record ID. A page arrives as its block, the blocks of its
/// content, and the collections, views and users those mention.
/// </summary>
public class RecordMap {

	/// <summary>The blocks, which include pages. The page a call was made for comes first.</summary>
	[JsonProperty("block")]
	public Dictionary<string, RecordBox<Block>> Blocks { get; set; } = new();

	/// <summary>The collections, the schemas of databases.</summary>
	[JsonProperty("collection")]
	public Dictionary<string, RecordBox<Collection>> Collections { get; set; } = new();

	/// <summary>The views of the collections.</summary>
	[JsonProperty("collection_view")]
	public Dictionary<string, RecordBox<CollectionView>> CollectionViews { get; set; } = new();

	/// <summary>The users the records mention.</summary>
	[JsonProperty("notion_user")]
	public Dictionary<string, RecordBox<User>> Users { get; set; } = new();

	/// <summary>The block of an ID, or null when the map does not hold it or Notion withheld it.</summary>
	/// <param name="blockId">The ID of the block, with dashes.</param>
	public Block GetBlock(string blockId)
		=> blockId != null && Blocks != null && Blocks.TryGetValue(blockId, out var box) ? box?.Value : null;

	/// <summary>The collection of an ID, or null when the map does not hold it or Notion withheld it.</summary>
	/// <param name="collectionId">The ID of the collection, with dashes.</param>
	public Collection GetCollection(string collectionId)
		=> collectionId != null && Collections != null && Collections.TryGetValue(collectionId, out var box) ? box?.Value : null;

	/// <summary>The collection view of an ID, or null when the map does not hold it or Notion withheld it.</summary>
	/// <param name="collectionViewId">The ID of the view, with dashes.</param>
	public CollectionView GetCollectionView(string collectionViewId)
		=> collectionViewId != null && CollectionViews != null && CollectionViews.TryGetValue(collectionViewId, out var box) ? box?.Value : null;

	/// <summary>The user of an ID, or null when the map does not hold it or Notion withheld it.</summary>
	/// <param name="userId">The ID of the user, with dashes.</param>
	public User GetUser(string userId)
		=> userId != null && Users != null && Users.TryGetValue(userId, out var box) ? box?.Value : null;

	/// <summary>
	/// The ID of the collection a database block shows, or null when the block shows none. The block names it itself, or its first
	/// view does for a linked database.
	/// </summary>
	/// <param name="block">A block of type <see cref="BlockType.CollectionView"/> or <see cref="BlockType.CollectionViewPage"/>.</param>
	public string GetCollectionId(Block block) {
		// A linked database has the collection on its view.
		Guard.ArgumentNotNull(block, nameof(block));
		return block.CollectionId
			?? block.Format?.CollectionPointer?.Id
			?? GetCollectionView(block.ViewIds?.FirstOrDefault())?.Format?.CollectionPointer?.Id;
	}

	/// <summary>The title of a block without formatting: its own title, or for a database the name of its collection. Empty when it has neither.</summary>
	/// <param name="block">The block.</param>
	public string GetTitle(Block block) {
		// A database block has no title of its own.
		Guard.ArgumentNotNull(block, nameof(block));
		if (block.Properties != null && block.Properties.ContainsKey(PropertyMap.Title))
			return block.Properties.GetText(PropertyMap.Title);
		return block.IsCollectionView ? PropertyMap.ToPlainText(GetCollection(GetCollectionId(block))?.Name) : string.Empty;
	}

	/// <summary>
	/// The IDs of every block that belongs to a page, the page itself first: its content to any depth, the pages its properties
	/// mention, and the blocks its synced blocks and links point to. The content of other pages inside it is not followed.
	/// </summary>
	/// <param name="rootBlockId">The ID of the page, or null for the first block of the map.</param>
	public string[] GetPageContentBlockIds(string rootBlockId = null) {
		// A map without blocks has no page.
		rootBlockId ??= Blocks?.Keys.FirstOrDefault();
		if (rootBlockId == null)
			return [];

		// Walk the page depth first. The stack holds what is still to visit, nearest block on top.
		var visited = new HashSet<string>(StringComparer.Ordinal);
		var ordered = new List<string>();
		var pending = new Stack<string>();
		pending.Push(rootBlockId);
		while (pending.Count > 0) {
			var blockId = pending.Pop();
			if (!visited.Add(blockId))
				continue;
			ordered.Add(blockId);
			var block = GetBlock(blockId);
			if (block == null)
				continue;
			var found = new List<string>();

			// A property whose value begins with a mention of a page brings that page in.
			foreach (var decorations in block.Properties?.Values ?? Enumerable.Empty<Decoration[]>()) {
				if (decorations is { Length: > 0 } && decorations[0]?.Formats is { Length: > 0 } formats
					&& formats[0] is { Type: DecorationType.Page, Text: { Length: > 0 } pageId })
					found.Add(pageId);
			}

			// A mirror brings in the synced block it shows, and a link the page it points to.
			if (block.Format?.TransclusionReferencePointer?.Id is { } syncedId)
				found.Add(syncedId);
			if (block.Format?.AliasPointer?.Id is { } aliasId)
				found.Add(aliasId);

			// The content of the page itself is followed, that of the pages inside it is theirs.
			if (block.Content != null && (blockId == rootBlockId || !block.IsPage))
				found.AddRange(block.Content);

			// Pushed in reverse, the blocks found come off the stack in their order.
			for (var i = found.Count - 1; i >= 0; i--)
				pending.Push(found[i]);
		}
		return ordered.ToArray();
	}

	/// <summary>Adds the records of another map to this one. A record both maps hold takes the other map's, which is the newer.</summary>
	/// <param name="other">The map to take records from, or null for none.</param>
	public void Merge(RecordMap other) {
		// Each table is merged by record ID.
		if (other == null)
			return;
		foreach (var (id, block) in other.Blocks ?? [])
			(Blocks ??= new())[id] = block;
		foreach (var (id, collection) in other.Collections ?? [])
			(Collections ??= new())[id] = collection;
		foreach (var (id, view) in other.CollectionViews ?? [])
			(CollectionViews ??= new())[id] = view;
		foreach (var (id, user) in other.Users ?? [])
			(Users ??= new())[id] = user;
	}
}
