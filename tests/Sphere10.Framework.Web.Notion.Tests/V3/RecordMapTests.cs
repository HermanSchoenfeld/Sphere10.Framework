// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V3;

namespace Sphere10.Framework.Web.Notion.Tests.V3;

/// <summary>
/// A <see cref="RecordMap"/> reads the records of a recorded reply of Notion, whichever nesting Notion boxed them in, and answers the
/// questions a caller has of a page: which blocks belong to it, which collection a database shows, and what a block is called.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class RecordMapTests {

	private const string RootPageId = "067dd719-a912-471e-a9a3-ac10710e7fdf";
	private const string CollectionPageId = "2fea615a-97a7-401c-81be-486e4eec2e94";
	private const string TableBlockId = "6d886ca8-7ab9-4c21-a16e-3b82b43a57fb";
	private const string TableCollectionId = "2d8aec23-8281-4a94-9090-caaf823dd21a";

	/// <summary>A recorded page reads into its blocks, collections, views and users, each with what Notion recorded of it.</summary>
	[Test]
	public async Task ARecordedPageReadsIntoItsRecords() {
		// The recorded reply holds a page, a page inside it and that page's content.
		var map = await ReadRecordedPageAsync();
		Assert.That(map.Blocks, Has.Count.EqualTo(8));
		Assert.That(map.Collections, Has.Count.EqualTo(2));
		Assert.That(map.CollectionViews, Has.Count.EqualTo(5));
		Assert.That(map.Users, Has.Count.EqualTo(2));

		// The page has its version, its exact edit time and the presentation the official API leaves out.
		var page = map.GetBlock(RootPageId);
		Assert.That(page.Type, Is.EqualTo(BlockType.Page));
		Assert.That(page.IsPage, Is.True);
		Assert.That(page.Version, Is.EqualTo(113));
		Assert.That(page.LastEditedOn, Is.EqualTo(new DateTime(2020, 7, 22, 12, 16, 0, DateTimeKind.Utc)));
		Assert.That(page.Content, Has.Length.EqualTo(34));
		Assert.That(page.Format.PageIcon, Is.EqualTo("🔥"));
		Assert.That(page.Format.PageCoverPosition, Is.EqualTo(0.5));
		Assert.That(map.Blocks[RootPageId].Role, Is.EqualTo("reader"));

		// A collection has its name and columns, a view its layout and columns, a user their name.
		var collection = map.GetCollection(TableCollectionId);
		Assert.That(PropertyMap.ToPlainText(collection.Name), Is.EqualTo("Table Kitchen Sink"));
		Assert.That(collection.Schema[")2xt"].Type, Is.EqualTo("number"));
		var view = map.GetCollectionView("0c7e54c9-32c2-4ed0-9b6d-edbef5a54cba");
		Assert.That(view.Type, Is.EqualTo("table"));
		Assert.That(view.Format.TableProperties[0].Property, Is.EqualTo("title"));
		Assert.That(view.Format.TableProperties[0].Width, Is.EqualTo(155));
		Assert.That(view.Query2["aggregations"], Is.Not.Null);
		Assert.That(map.GetUser("db401f86-4012-4d18-9445-236978ef32df").Name, Is.EqualTo("Travis Fischer"));
	}

	/// <summary>Notion boxes a record once or twice. Either way the box holds the record and the role beside it.</summary>
	[TestCase("""{ "role": "reader", "value": { "id": "b1", "type": "text", "version": 7 } }""")]
	[TestCase("""{ "spaceId": "s1", "value": { "role": "reader", "value": { "id": "b1", "type": "text", "version": 7 } } }""")]
	public void ABoxHoldsItsRecordWhateverItsNesting(string json) {
		var box = JsonConvert.DeserializeObject<RecordBox<Block>>(json);
		Assert.That(box.Role, Is.EqualTo("reader"));
		Assert.That(box.Value.Id, Is.EqualTo("b1"));
		Assert.That(box.Value.Version, Is.EqualTo(7));
	}

	/// <summary>A record the caller may not read arrives as a box with a role and nothing in it.</summary>
	[TestCase("""{ "role": "none" }""", "none")]
	[TestCase("""{ "value": { "role": "none" } }""", "none")]
	[TestCase("{}", null)]
	public void AWithheldRecordIsABoxWithoutAValue(string json, string expectedRole) {
		var box = JsonConvert.DeserializeObject<RecordBox<Block>>(json);
		Assert.That(box.Value, Is.Null);
		Assert.That(box.Role, Is.EqualTo(expectedRole));
	}

	/// <summary>A box is written singly, so a map that was read from either nesting is stored in one form.</summary>
	[Test]
	public void ABoxIsWrittenSingly() {
		var box = JsonConvert.DeserializeObject<RecordBox<User>>("""{ "value": { "role": "reader", "value": { "id": "u1", "given_name": "Ada" } } }""");
		var written = JObject.Parse(JsonConvert.SerializeObject(box));
		Assert.That((string)written["role"], Is.EqualTo("reader"));
		Assert.That((string)written["value"]["id"], Is.EqualTo("u1"));
		Assert.That((string)written["value"]["given_name"], Is.EqualTo("Ada"));
	}

	/// <summary>
	/// A sharing rule's role is a name, or for an integration the capabilities it grants. Both are read, and written back as they came.
	/// </summary>
	[Test]
	public void ASharingRoleIsANameOrTheCapabilitiesOfAnIntegration() {
		const string json = """
			{ "id": "b1", "type": "page", "permissions": [
				{ "role": "editor", "type": "user_permission" },
				{ "role": { "read_content": true, "insert_content": false }, "type": "bot_permission" } ] }
			""";
		var block = JsonConvert.DeserializeObject<Block>(json);
		Assert.That(block.Permissions[0].Role, Is.EqualTo("editor"));
		Assert.That(block.Permissions[0].Capabilities, Is.Null);
		Assert.That(block.Permissions[1].Role, Is.Null);
		Assert.That(block.Permissions[1].Capabilities["read_content"], Is.True);
		Assert.That(block.Permissions[1].Capabilities["insert_content"], Is.False);

		var written = JObject.Parse(JsonConvert.SerializeObject(block));
		Assert.That((string)written["permissions"][0]["role"], Is.EqualTo("editor"));
		Assert.That((bool)written["permissions"][1]["role"]["read_content"], Is.True);
		Assert.That(written["permissions"][1]["type"].ToString(), Is.EqualTo("bot_permission"));
	}

	/// <summary>Members of a record that the types do not name are kept and written back.</summary>
	[Test]
	public void MembersWithoutAPropertyAreKept() {
		var block = JsonConvert.DeserializeObject<Block>("""{ "id": "b1", "type": "text", "shard_id": 759545, "format": { "block_color": "red", "new_setting": true } }""");
		Assert.That((int)block.AdditionalData["shard_id"], Is.EqualTo(759545));
		Assert.That((bool)block.Format.AdditionalData["new_setting"], Is.True);
		var written = JObject.Parse(JsonConvert.SerializeObject(block));
		Assert.That((int)written["shard_id"], Is.EqualTo(759545));
		Assert.That((bool)written["format"]["new_setting"], Is.True);
	}

	/// <summary>A record is in the trash only when it says so. One that does not say is read as alive.</summary>
	[TestCase("""{ "id": "r1" }""", true)]
	[TestCase("""{ "id": "r1", "alive": true }""", true)]
	[TestCase("""{ "id": "r1", "alive": false }""", false)]
	public void ARecordIsAliveUnlessItSaysOtherwise(string json, bool expected) {
		Assert.That(JsonConvert.DeserializeObject<Block>(json).Alive, Is.EqualTo(expected));
		Assert.That(JsonConvert.DeserializeObject<Collection>(json).Alive, Is.EqualTo(expected));
		Assert.That(JsonConvert.DeserializeObject<CollectionView>(json).Alive, Is.EqualTo(expected));
	}

	/// <summary>The blocks of a page are the page, then its content in order. A page inside it is listed, its content is not.</summary>
	[Test]
	public async Task TheBlocksOfAPageStopAtThePagesInsideIt() {
		// The root page lists its 34 children, of which the recorded reply holds one, a page with six blocks of its own.
		var map = await ReadRecordedPageAsync();
		var ids = map.GetPageContentBlockIds(RootPageId);
		Assert.That(ids[0], Is.EqualTo(RootPageId));
		Assert.That(ids.Skip(1), Is.EqualTo(map.GetBlock(RootPageId).Content));
		Assert.That(ids, Does.Contain(CollectionPageId));
		Assert.That(ids, Does.Not.Contain(TableBlockId));

		// Asked for the inner page, its own content is followed.
		var innerIds = map.GetPageContentBlockIds(CollectionPageId);
		Assert.That(innerIds, Is.EqualTo(new[] { CollectionPageId }.Concat(map.GetBlock(CollectionPageId).Content)));

		// Without an ID the first block of the map is the page.
		Assert.That(map.GetPageContentBlockIds()[0], Is.EqualTo(RootPageId));
	}

	/// <summary>A page's blocks include what its content points to: nested content, a synced block's original, a link's target and a mentioned page.</summary>
	[Test]
	public void TheBlocksOfAPageFollowNestingAndPointers() {
		// A page with a toggle that holds a paragraph, a mirror of a synced block, a link to a page and a relation property.
		var map = JsonConvert.DeserializeObject<RecordMap>(
			"""
			{
				"block": {
					"page": { "value": { "id": "page", "type": "page", "content": ["toggle", "mirror", "alias"], "properties": { "rel": [["‣", [["p", "related"]]]] } } },
					"toggle": { "value": { "id": "toggle", "type": "toggle", "content": ["inner"] } },
					"inner": { "value": { "id": "inner", "type": "text" } },
					"mirror": { "value": { "id": "mirror", "type": "transclusion_reference",
						"format": { "transclusion_reference_pointer": { "id": "original", "table": "block" } } } },
					"alias": { "value": { "id": "alias", "type": "alias", "format": { "alias_pointer": { "id": "target", "table": "block" } } } },
					"original": { "value": { "id": "original", "type": "transclusion_container", "content": ["synced"] } }
				}
			}
			"""
		);

		// Each block comes once, in the order the page reaches it. What the map does not hold is still listed, for fetching.
		Assert.That(map.GetPageContentBlockIds("page"), Is.EqualTo(new[] { "page", "related", "toggle", "inner", "mirror", "original", "synced", "alias", "target" }));
	}

	/// <summary>A database block names its collection itself, through its pointer, or through its first view when it is a linked database.</summary>
	[Test]
	public async Task ADatabaseBlockNamesItsCollection() {
		// The recorded table block names the collection itself.
		var map = await ReadRecordedPageAsync();
		Assert.That(map.GetCollectionId(map.GetBlock(TableBlockId)), Is.EqualTo(TableCollectionId));

		// A block with a pointer in its format names it there.
		var pointed = new Block { Type = BlockType.CollectionView,
			Format = new BlockFormat { CollectionPointer = new RecordPointer(RecordPointer.CollectionTable, "c1") } };
		Assert.That(map.GetCollectionId(pointed), Is.EqualTo("c1"));

		// A linked database has it on its view.
		map.CollectionViews["v1"] = new RecordBox<CollectionView> {
			Value = new CollectionView { Id = "v1", Format = new CollectionViewFormat { CollectionPointer = new RecordPointer(RecordPointer.CollectionTable, "c2") } }
		};
		Assert.That(map.GetCollectionId(new Block { Type = BlockType.CollectionView, ViewIds = ["v1"] }), Is.EqualTo("c2"));

		// A block that shows no collection names none.
		Assert.That(map.GetCollectionId(new Block { Type = BlockType.Text }), Is.Null);
	}

	/// <summary>A block is called by its title, and a database by the name of its collection.</summary>
	[Test]
	public async Task ABlockIsCalledByItsTitleOrItsCollection() {
		var map = await ReadRecordedPageAsync();
		Assert.That(map.GetTitle(map.GetBlock(RootPageId)), Is.EqualTo("notion2site minimal test"));
		Assert.That(map.GetTitle(map.GetBlock(TableBlockId)), Is.EqualTo("Table Kitchen Sink"));
		Assert.That(map.GetTitle(new Block { Type = BlockType.Divider }), Is.Empty);
	}

	/// <summary>Merging adds the records of another map and takes its record where both have one.</summary>
	[Test]
	public void MergingTakesTheOtherMapsRecords() {
		// Two maps that share one block at different versions.
		var map = JsonConvert.DeserializeObject<RecordMap>("""{ "block": { "a": { "value": { "id": "a", "version": 1 } }, "b": { "value": { "id": "b", "version": 1 } } } }""");
		var newer = JsonConvert.DeserializeObject<RecordMap>(
			"""{ "block": { "b": { "value": { "id": "b", "version": 2 } }, "c": { "value": { "id": "c", "version": 1 } } }, "collection": { "k": { "value": { "id": "k" } } } }"""
		);
		map.Merge(newer);

		// The shared block is the newer one, and the rest of both maps is there.
		Assert.That(map.Blocks.Keys, Is.EquivalentTo(new[] { "a", "b", "c" }));
		Assert.That(map.GetBlock("b").Version, Is.EqualTo(2));
		Assert.That(map.GetCollection("k"), Is.Not.Null);
	}

	/// <summary>A record the map does not hold, or holds withheld, is null.</summary>
	[Test]
	public void ARecordTheMapDoesNotHoldIsNull() {
		var map = JsonConvert.DeserializeObject<RecordMap>("""{ "block": { "hidden": { "role": "none" } } }""");
		Assert.That(map.GetBlock("hidden"), Is.Null);
		Assert.That(map.GetBlock("absent"), Is.Null);
		Assert.That(map.GetBlock(null), Is.Null);
		Assert.That(map.GetCollection("absent"), Is.Null);
		Assert.That(map.GetCollectionView("absent"), Is.Null);
		Assert.That(map.GetUser("absent"), Is.Null);
	}

	/// <summary>Reads the records of the recorded reply to a request for a page.</summary>
	private static async Task<RecordMap> ReadRecordedPageAsync()
		=> JsonConvert.DeserializeObject<PageChunk>(await File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "V3", "Data",
			"LoadPageChunkResponse.json"))).RecordMap;
}
