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
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V3;

namespace Sphere10.Framework.Web.Notion.Tests.V3;

/// <summary>
/// <see cref="NotionClient"/> sends each call of the private API in the form Notion's own applications use and reads the replies into
/// records. The request shapes are those of react-notion-x, and the page reply is one it recorded.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class NotionClientTests {

	private const string RootPageId = "067dd719-a912-471e-a9a3-ac10710e7fdf";
	private const string CollectionPageId = "2fea615a-97a7-401c-81be-486e4eec2e94";
	private const string TableCollectionId = "2d8aec23-8281-4a94-9090-caaf823dd21a";
	private const string NumbersCollectionId = "efeb55b2-3085-4481-9445-b9082d11b26d";
	private const string RowFile = "https://s3-us-west-2.amazonaws.com/secure.notion-static.com/file-id/kale.png";

	/// <summary>A reply without records.</summary>
	private const string NoRecords = """{ "recordMap": { "block": {} } }""";

	/// <summary>The reply to a query of a view: one row, which holds a file Notion hosts.</summary>
	private const string OneRow =
		"""
		{
			"result": { "type": "reducer", "reducerResults": { "collection_group_results": { "type": "results", "blockIds": ["row-1"], "hasMore": false } },
				"sizeHint": 1 },
			"recordMap": {
				"block": {
					"row-1": {
						"role": "reader",
						"value": {
							"id": "row-1", "type": "page", "parent_table": "collection", "parent_id": "2d8aec23-8281-4a94-9090-caaf823dd21a",
							"properties": { "title": [["Lacinato kale"]],
								"-NUI": [["kale.png", [["a", "https://s3-us-west-2.amazonaws.com/secure.notion-static.com/file-id/kale.png"]]]] }
						}
					}
				}
			}
		}
		""";

	/// <summary>A page is asked for by its dashed ID, whichever form the caller gave, and the reply is read into records.</summary>
	[Test]
	public async Task LoadPageChunkAsksForThePageByItsDashedId() {
		// Ask for a part of a page by its address.
		using var client = new ScriptedNotionClient().Answer(await ReadDataAsync("LoadPageChunkResponse.json"));
		var chunk = await client.LoadPageChunkAsync("https://www.notion.so/saasifysh/Embeds-067dd719a912471ea9a3ac10710e7fdf?pvs=4", limit: 30, chunkNumber: 2);

		// The call is a POST of JSON to the endpoint, with the ID dashed and the position at the start.
		var sent = client.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/api/v3/loadPageChunk"));
		Assert.That(sent.ContentType, Is.EqualTo("application/json"));
		AssertJson(sent.Body, $$"""{ "pageId": "{{RootPageId}}", "limit": 30, "chunkNumber": 2, "cursor": { "stack": [] }, "verticalColumns": false }""");

		// The reply is the recorded page, complete in one part.
		Assert.That(chunk.RecordMap.Blocks, Has.Count.EqualTo(8));
		Assert.That(chunk.RecordMap.GetBlock(RootPageId).Type, Is.EqualTo(BlockType.Page));
		Assert.That(chunk.Cursor.Stack, Is.Empty);
	}

	/// <summary>Text that holds no ID is refused before anything is sent.</summary>
	[Test]
	public void LoadPageChunkRejectsTextWithoutAnId() {
		using var client = new ScriptedNotionClient().Answer(NoRecords);
		Assert.That(() => client.LoadPageChunkAsync("Twitter-Automation-Tool"), Throws.ArgumentException);
		Assert.That(client.Requests, Is.Empty);
	}

	/// <summary>A client with a session sends it as the cookie Notion's own applications send.</summary>
	[Test]
	public async Task ARequestCarriesTheSessionCookie() {
		using var client = new ScriptedNotionClient().Answer(NoRecords);
		await client.GetBlocksAsync(["b1"]);
		Assert.That(client.Request.Headers["Cookie"], Is.EqualTo("token_v2=" + ScriptedNotionClient.TokenV2));
		Assert.That(client.Request.Headers.ContainsKey("User-Agent"), Is.True);
		Assert.That(client.Request.Headers.ContainsKey("x-notion-active-user-header"), Is.False);
	}

	/// <summary>A client without a session sends no cookie, and reads what the public may read.</summary>
	[Test]
	public async Task AClientWithoutASessionSendsNoCookie() {
		using var client = new ScriptedNotionClient(tokenV2: null).Answer(NoRecords);
		await client.GetBlocksAsync(["b1"]);
		Assert.That(client.Request.Headers.ContainsKey("Cookie"), Is.False);
	}

	/// <summary>The user to act as is named on the request when one was chosen.</summary>
	[Test]
	public async Task TheActingUserIsNamedWhenChosen() {
		using var client = new ScriptedNotionClient(activeUserId: "db401f86-4012-4d18-9445-236978ef32df").Answer(NoRecords);
		await client.GetBlocksAsync(["b1"]);
		Assert.That(client.Request.Headers["x-notion-active-user-header"], Is.EqualTo("db401f86-4012-4d18-9445-236978ef32df"));
	}

	/// <summary>Records of any table are asked for at their current state, and come back with their versions.</summary>
	[Test]
	public async Task SyncRecordValuesAsksForTheCurrentStateOfEachRecord() {
		// Ask for a block and a collection in one call.
		using var client = new ScriptedNotionClient().Answer("""{ "recordMap": { "block": { "b1": { "role": "reader", "value": { "id": "b1", "version": 9, "last_edited_time": 1595420160000 } } } } }""");
		var records = await client.SyncRecordValuesAsync([new RecordPointer(RecordPointer.BlockTable, "b1"), new RecordPointer(RecordPointer.CollectionTable, "c1")]);

		// A version of minus one asks for whatever is current.
		Assert.That(client.Request.Path, Is.EqualTo("/api/v3/syncRecordValuesMain"));
		AssertJson(client.Request.Body, """{ "requests": [{ "table": "block", "id": "b1", "version": -1 }, { "table": "collection", "id": "c1", "version": -1 }] }""");
		Assert.That(records.RecordMap.GetBlock("b1").Version, Is.EqualTo(9));
		Assert.That(records.RecordMap.GetBlock("b1").LastEditedTime, Is.EqualTo(1595420160000));
	}

	/// <summary>Blocks are records of the block table.</summary>
	[Test]
	public async Task GetBlocksAsksForBlockRecords() {
		using var client = new ScriptedNotionClient().Answer(NoRecords);
		await client.GetBlocksAsync(["b1", "b2"]);
		AssertJson(client.Request.Body, """{ "requests": [{ "table": "block", "id": "b1", "version": -1 }, { "table": "block", "id": "b2", "version": -1 }] }""");
	}

	/// <summary>Views are records of the collection view table, and each comes back with its version and how its author arranged it.</summary>
	[Test]
	public async Task GetCollectionViewsAsksForViewRecords() {
		// Notion answers with a board whose author ordered its columns and hid one.
		using var client = new ScriptedNotionClient().Answer(
			"""
			{ "recordMap": { "collection_view": { "v1": { "role": "reader", "value": {
				"id": "v1", "version": 7, "type": "board", "name": "By status", "parent_id": "b1", "space_id": "s1", "page_sort": ["p2", "p1"],
				"format": { "board_columns": [
					{ "property": "st", "value": { "type": "select", "value": "Done" } },
					{ "property": "st", "hidden": true, "value": { "type": "select" } }
				] }
			} } } } }
			"""
		);
		var records = await client.GetCollectionViewsAsync(["v1", "v2"]);

		// Both views were asked for in the one call.
		AssertJson(client.Request.Body, """{ "requests": [{ "table": "collection_view", "id": "v1", "version": -1 }, { "table": "collection_view", "id": "v2", "version": -1 }] }""");

		// The view that Notion returned tells its version, its dragged order and its groups. The other is absent.
		var view = records.RecordMap.GetCollectionView("v1");
		Assert.That(view.Version, Is.EqualTo(7));
		Assert.That(view.PageSort, Is.EqualTo(new[] { "p2", "p1" }));
		var groups = view.GetGroups();
		Assert.That(groups.Select(group => group.Value.Text), Is.EqualTo(new[] { "Done", null }));
		Assert.That(groups.Select(group => group.Hidden), Is.EqualTo(new[] { false, true }));
		Assert.That(groups[0].Property, Is.EqualTo("st"));
		Assert.That(records.RecordMap.GetCollectionView("v2"), Is.Null);
	}

	/// <summary>A board reads its columns under either name Notion stores them by, any other view reads its groups, and a view without groups has none.</summary>
	[Test]
	public void AViewReadsItsGroupsWhereverItStoresThem() {
		// A newer board stores its columns under a second name, which wins over the first.
		var board = JsonConvert.DeserializeObject<CollectionView>(
			"""{ "type": "board", "format": { "board_columns": [{ "value": { "type": "select", "value": "Old" } }], "board_groups2": [{ "value": { "type": "select", "value": "New" } }] } }"""
		);
		Assert.That(board.GetGroups().Select(group => group.Value.Text), Is.EqualTo(new[] { "New" }));

		// A grouped table stores its groups apart from a board's columns. A group of a range holds an object, which is no text.
		var table = JsonConvert.DeserializeObject<CollectionView>(
			"""{ "type": "table", "format": { "collection_groups": [{ "value": { "type": "number", "value": { "range": { "start": 0, "end": 10 } } } }, { "value": { "type": "checkbox", "value": true } }] } }"""
		);
		Assert.That(table.GetGroups().Select(group => group.Value.Text), Is.EqualTo(new[] { null, "True" }));
		Assert.That(table.GetGroups()[0].Value.Value["range"]["end"].Value<int>(), Is.EqualTo(10));

		// A view that is not grouped has no groups.
		Assert.That(new CollectionView { Type = "table" }.GetGroups(), Is.Empty);
	}

	/// <summary>Users are asked for by ID and returned in the order asked.</summary>
	[Test]
	public async Task GetUsersReadsTheUsersInTheOrderAsked() {
		// Notion answers with one user and one it withholds.
		using var client = new ScriptedNotionClient()
			.Answer("""{ "results": [{ "role": "reader", "value": { "id": "u1", "given_name": "Ada", "family_name": "Lovelace", "email": "ada@example.com" } }, { "role": "none" }] }""");
		var users = await client.GetUsersAsync(["u1", "u2"]);

		// The request names the user table, and the reply keeps its order.
		Assert.That(client.Request.Path, Is.EqualTo("/api/v3/getRecordValues"));
		AssertJson(client.Request.Body, """{ "requests": [{ "id": "u1", "table": "notion_user" }, { "id": "u2", "table": "notion_user" }] }""");
		Assert.That(users.Results, Has.Length.EqualTo(2));
		Assert.That(users.Results[0].Value.Name, Is.EqualTo("Ada Lovelace"));
		Assert.That(users.Results[1].Value, Is.Null);
	}

	/// <summary>A query without a view asks for every row, in the client's time zone.</summary>
	[Test]
	public async Task AQueryWithoutAViewAsksForEveryRow() {
		using var client = new ScriptedNotionClient().Answer(OneRow);
		var rows = await client.QueryCollectionAsync("c1", "v1");

		// The request names the collection and the view, and its loader lists rows without filter or sort.
		var sent = client.Request;
		Assert.That(sent.Path, Is.EqualTo("/api/v3/queryCollection"));
		Assert.That(sent.Query, Is.EqualTo("?src=initial_load"));
		Assert.That(sent.Headers.ContainsKey("x-notion-space-id"), Is.False);
		AssertJson(
			sent.Body,
			"""
			{
				"collection": { "id": "c1" },
				"collectionView": { "id": "v1" },
				"source": { "type": "collection", "id": "c1" },
				"loader": {
					"type": "reducer",
					"reducers": { "collection_group_results": { "type": "results", "limit": 999, "loadContentCover": true } },
					"sort": [],
					"filter": { "filters": [], "operator": "and" },
					"searchQuery": "",
					"userTimeZone": "America/New_York"
				}
			}
			"""
		);

		// The reply names the rows the view shows and holds their records.
		Assert.That(rows.Result.BlockIds, Is.EqualTo(new[] { "row-1" }));
		Assert.That(rows.Result.SizeHint, Is.EqualTo(1));
		Assert.That(rows.RecordMap.GetBlock("row-1").Properties.GetText(PropertyMap.Title), Is.EqualTo("Lacinato kale"));
	}

	/// <summary>A query of a view takes over the view's sort and aggregations, and narrows the rows by its quick filters and its saved filter.</summary>
	[Test]
	public async Task AQueryOfAViewAppliesItsSortAndFilters() {
		// A table sorted by title, with a quick filter on one column and a saved filter on another.
		var view = JsonConvert.DeserializeObject<CollectionView>(
			"""
			{
				"id": "v1",
				"type": "table",
				"query2": {
					"sort": [{ "property": "title", "direction": "ascending" }],
					"aggregations": [{ "aggregator": "count", "property": "title" }],
					"filter": { "operator": "and",
						"filters": [{ "property": "abcd", "filter": { "operator": "checkbox_is", "value": { "type": "exact", "value": true } } }] }
				},
				"format": {
					"property_filters": [{ "id": "f1",
						"filter": { "property": "efgh", "filter": { "operator": "enum_is", "value": { "type": "exact", "value": "Done" } } } }]
				}
			}
			"""
		);
		using var client = new ScriptedNotionClient().Answer(OneRow);
		await client.QueryCollectionAsync("c1", "v1", view,
			new QueryCollectionOptions { Limit = 50, SearchQuery = "kale", UserTimeZone = "Australia/Brisbane", SpaceId = "s1" });

		// The workspace goes in a header, and the loader holds the view's query with both filters joined.
		Assert.That(client.Request.Headers["x-notion-space-id"], Is.EqualTo("s1"));
		AssertJson(
			JObject.Parse(client.Request.Body)["loader"].ToString(),
			"""
			{
				"type": "reducer",
				"reducers": { "collection_group_results": { "type": "results", "limit": 50, "loadContentCover": true } },
				"sort": [{ "property": "title", "direction": "ascending" }],
				"aggregations": [{ "aggregator": "count", "property": "title" }],
				"filter": {
					"filters": [
						{ "filter": { "operator": "enum_is", "value": { "type": "exact", "value": "Done" } }, "property": "efgh" },
						{ "property": "abcd", "filter": { "operator": "checkbox_is", "value": { "type": "exact", "value": true } } }
					],
					"operator": "and"
				},
				"searchQuery": "kale",
				"userTimeZone": "Australia/Brisbane"
			}
			"""
		);
	}

	/// <summary>A query of a board asks for its columns in their order, and for each column its rows and their number.</summary>
	[Test]
	public async Task AQueryOfABoardAsksForEachColumn() {
		// A board grouped by a select column, with a column for one choice and one for rows without a choice.
		var view = JsonConvert.DeserializeObject<CollectionView>(
			"""
			{
				"id": "v1",
				"type": "board",
				"query2": { "aggregations": [{ "aggregator": "count" }] },
				"format": {
					"board_columns_by": { "property": "UA6Q", "type": "select", "sort": { "type": "manual" } },
					"board_columns": [{ "property": "UA6Q", "value": { "type": "select", "value": "Done" } }, { "property": "UA6Q", "value": { "type": "select" } }]
				}
			}
			"""
		);
		using var client = new ScriptedNotionClient().Answer(OneRow);
		await client.QueryCollectionAsync("c1", "v1", view);

		// The loader has no flat list of rows. The column without a choice holds the rows where the column is empty.
		AssertJson(
			JObject.Parse(client.Request.Body)["loader"].ToString(),
			"""
			{
				"type": "reducer",
				"reducers": {
					"board_columns": {
						"type": "groups",
						"version": "v2",
						"groupBy": { "property": "UA6Q", "type": "select", "sort": { "type": "manual" } },
						"groupSortPreference": [{ "property": "UA6Q", "value": { "type": "select", "value": "Done" } },
							{ "property": "UA6Q", "value": { "type": "select" } }],
						"limit": 999
					},
					"board:select:Done": {
						"type": "aggregation",
						"aggregation": { "aggregator": "count" },
						"filter": { "operator": "and",
							"filters": [{ "property": "UA6Q", "filter": { "operator": "enum_is", "value": { "type": "exact", "value": "Done" } } }] }
					},
					"results:select:Done": {
						"type": "results",
						"limit": 999,
						"filter": { "operator": "and",
							"filters": [{ "property": "UA6Q", "filter": { "operator": "enum_is", "value": { "type": "exact", "value": "Done" } } }] }
					},
					"board:select:uncategorized": {
						"type": "aggregation",
						"aggregation": { "aggregator": "count" },
						"filter": { "operator": "and", "filters": [{ "property": "UA6Q", "filter": { "operator": "is_empty" } }] }
					},
					"results:select:uncategorized": {
						"type": "results",
						"limit": 999,
						"filter": { "operator": "and", "filters": [{ "property": "UA6Q", "filter": { "operator": "is_empty" } }] }
					}
				},
				"aggregations": [{ "aggregator": "count" }],
				"filter": { "filters": [], "operator": "and" },
				"searchQuery": "",
				"userTimeZone": "America/New_York"
			}
			"""
		);
	}

	/// <summary>Each file to sign is named with the block that holds it, and the signed addresses come back in the order asked.</summary>
	[Test]
	public async Task GetSignedFileUrlsNamesTheBlockOfEachFile() {
		using var client = new ScriptedNotionClient().Answer("""{ "signedUrls": ["https://file.notion.com/signed-1", null] }""");
		var signed = await client.GetSignedFileUrlsAsync([new SignedUrlRequest("attachment:f1:a.png", "b1"), new SignedUrlRequest("attachment:f2:b.png", "b2")]);

		// The request holds each file with its block, and a file Notion would not sign keeps its place.
		Assert.That(client.Request.Path, Is.EqualTo("/api/v3/getSignedFileUrls"));
		AssertJson(
			client.Request.Body,
			"""
			{
				"urls": [
					{ "permissionRecord": { "id": "b1", "table": "block" }, "url": "attachment:f1:a.png" },
					{ "permissionRecord": { "id": "b2", "table": "block" }, "url": "attachment:f2:b.png" }
				]
			}
			"""
		);
		Assert.That(signed.SignedUrls, Is.EqualTo(new[] { "https://file.notion.com/signed-1", null }));
	}

	/// <summary>Every file Notion hosts is signed, wherever a block mentions it, and files of other sites are left alone.</summary>
	[Test]
	public async Task AddSignedUrlsSignsEveryFileNotionHosts() {
		// An image, a page with a cover, an icon and a file property, and an image whose source is an address of Notion's image proxy.
		const string imageSource = "attachment:image-id:image.png";
		const string proxiedSource = "attachment:proxied-image-id:proxied-image.png";
		const string pageCover = "attachment:cover-id:cover.jpg";
		const string pageIcon = "https://s3-us-west-2.amazonaws.com/secure.notion-static.com/icon-id/icon.png";
		const string propertyFile = "https://prod-files-secure.s3.us-west-2.amazonaws.com/property-id/property.png";
		const string bookmarkImage = "https://github.githubassets.com/images/modules/open_graph/github-logo.png";
		var map = JsonConvert.DeserializeObject<ExtendedRecordMap>(
			$$"""
			{
				"block": {
					"image-block": { "role": "reader",
						"value": { "id": "image-block", "type": "image", "parent_table": "block", "properties": { "source": [["{{imageSource}}"]] } } },
					"page-block": {
						"role": "reader",
						"value": {
							"id": "page-block", "type": "page", "parent_table": "block",
							"format": { "page_cover": "{{pageCover}}", "page_icon": "{{pageIcon}}", "bookmark_cover": "{{bookmarkImage}}" },
							"properties": { "files": [["property file", [["a", "{{propertyFile}}"]]]] }
						}
					},
					"proxy-image-block": {
						"role": "reader",
						"value": {
							"id": "proxy-image-block", "type": "image", "parent_table": "block",
							"properties": { "source": [["https://app.notion.com/image/attachment%3Aproxied-image-id%3Aproxied-image.png?table=block&id=proxy-image-block&cache=v2"]] }
						}
					}
				}
			}
			"""
		);
		using var client = new ScriptedNotionClient().Answer("""{ "signedUrls": ["signed-1", "signed-2", "signed-3", "signed-4", "signed-5"] }""");
		await client.AddSignedUrlsAsync(map);

		// One request asks for the five files, each once and with its block.
		var asked = (JArray)JObject.Parse(client.Request.Body)["urls"];
		Assert.That(asked.Select(file => (string)file["url"]), Is.EqualTo(new[] { imageSource, pageCover, pageIcon, propertyFile, proxiedSource }));
		Assert.That(
			asked.Select(file => (string)file["permissionRecord"]["id"]),
			Is.EqualTo(new[] { "image-block", "page-block", "page-block", "page-block", "proxy-image-block" })
		);

		// Each signed address is found by the file's source, and a block's main file by the block's ID too.
		Assert.That(map.SignedUrls[imageSource], Is.EqualTo("signed-1"));
		Assert.That(map.SignedUrls["image-block"], Is.EqualTo("signed-1"));
		Assert.That(map.SignedUrls[pageCover], Is.EqualTo("signed-2"));
		Assert.That(map.SignedUrls["page-block"], Is.EqualTo("signed-2"));
		Assert.That(map.SignedUrls[pageIcon], Is.EqualTo("signed-3"));
		Assert.That(map.SignedUrls[propertyFile], Is.EqualTo("signed-4"));
		Assert.That(map.SignedUrls[proxiedSource], Is.EqualTo("signed-5"));
		Assert.That(map.SignedUrls["proxy-image-block"], Is.EqualTo("signed-5"));
		Assert.That(map.SignedUrls.ContainsKey(bookmarkImage), Is.False);
	}

	/// <summary>A file Notion does not sign leaves no entry, and the files after it keep their own addresses.</summary>
	[Test]
	public async Task AddSignedUrlsKeepsEachFilesPlace() {
		// Two images, of which Notion signs only the second.
		var map = JsonConvert.DeserializeObject<ExtendedRecordMap>(
			"""
			{
				"block": {
					"first": { "role": "reader", "value": { "id": "first", "type": "image", "properties": { "source": [["attachment:first-id:first.png"]] } } },
					"second": { "role": "reader", "value": { "id": "second", "type": "image", "properties": { "source": [["attachment:second-id:second.png"]] } } }
				}
			}
			"""
		);
		using var client = new ScriptedNotionClient().Answer("""{ "signedUrls": [null, "https://file.notion.com/signed-second"] }""");
		await client.AddSignedUrlsAsync(map);

		// Only the second image has a signed address, under its source and its block.
		Assert.That(map.SignedUrls.Keys, Is.EquivalentTo(new[] { "attachment:second-id:second.png", "second" }));
		Assert.That(map.SignedUrls["second"], Is.EqualTo("https://file.notion.com/signed-second"));
	}

	/// <summary>A map without files of Notion's asks for nothing.</summary>
	[Test]
	public async Task AddSignedUrlsAsksNothingWithoutFiles() {
		var map = JsonConvert.DeserializeObject<ExtendedRecordMap>("""{ "block": { "b1": { "value": { "id": "b1", "type": "image", "properties": { "source": [["https://images.unsplash.com/a.jpg"]] } } } } }""");
		using var client = new ScriptedNotionClient().Answer("""{ "signedUrls": [] }""");
		await client.AddSignedUrlsAsync(map);
		Assert.That(client.Requests, Is.Empty);
		Assert.That(map.SignedUrls, Is.Empty);
	}

	/// <summary>A page is gathered with the rows of every view of every database on it, and with its files signed.</summary>
	[Test]
	public async Task GetPageGathersTheRowsOfEveryViewOnThePage() {
		// The recorded page holds two databases, one with four views and one with one, and all of its own blocks.
		using var client = new ScriptedNotionClient()
			.AnswerTo("loadPageChunk", await ReadDataAsync("LoadPageChunkResponse.json"))
			.AnswerTo("queryCollection", OneRow)
			.AnswerTo("getSignedFileUrls", """{ "signedUrls": ["https://file.notion.com/signed-kale"] }""");
		var page = await client.GetPageAsync(CollectionPageId);

		// Nothing was missing, so no block was fetched, and each of the five views was queried once.
		Assert.That(client.RequestsTo("loadPageChunk"), Has.Length.EqualTo(1));
		Assert.That(client.RequestsTo("syncRecordValuesMain"), Is.Empty);
		var queried = client.RequestsTo("queryCollection").Select(request => JObject.Parse(request.Body))
			.Select(body => $"{body["collection"]["id"]}/{body["collectionView"]["id"]}");
		Assert.That(
			queried,
			Is.EquivalentTo(
				new[] {
					TableCollectionId + "/0c7e54c9-32c2-4ed0-9b6d-edbef5a54cba",
					TableCollectionId + "/ab639a5a-853e-45e1-9ef7-133b486c0acf",
					TableCollectionId + "/0f4b7e0e-ac5d-4ef6-ae23-b324459f0bc3",
					TableCollectionId + "/bdffa1d3-dc8f-4a5e-8772-9b1bc106e799",
					NumbersCollectionId + "/0cdd3740-f8c3-4a4e-a953-9742eda52e71"
				}
			)
		);

		// The map holds the rows of each view by collection and view, and the row's record.
		Assert.That(page.CollectionQueries[TableCollectionId], Has.Count.EqualTo(4));
		Assert.That(page.CollectionQueries[NumbersCollectionId], Has.Count.EqualTo(1));
		Assert.That(page.CollectionQueries[TableCollectionId]["0c7e54c9-32c2-4ed0-9b6d-edbef5a54cba"].BlockIds, Is.EqualTo(new[] { "row-1" }));
		Assert.That(page.GetBlock("row-1").Properties.GetText(PropertyMap.Title), Is.EqualTo("Lacinato kale"));
		Assert.That(page.GetBlock(CollectionPageId), Is.Not.Null);

		// The one file Notion hosts, on the row, was signed.
		Assert.That(client.RequestsTo("getSignedFileUrls"), Has.Length.EqualTo(1));
		Assert.That(page.SignedUrls[RowFile], Is.EqualTo("https://file.notion.com/signed-kale"));
	}

	/// <summary>Blocks a page refers to that its first part left out are fetched, and so are the blocks those refer to.</summary>
	[Test]
	public async Task GetPageFetchesTheBlocksTheFirstPartLeftOut() {
		// The recorded page lists 34 children and holds one. Notion returns one more, a paragraph with a child of its own, and then nothing.
		const string paragraphId = "3478af43-8028-4002-be15-9ff1411ded2a";
		using var client = new ScriptedNotionClient()
			.AnswerTo("loadPageChunk", await ReadDataAsync("LoadPageChunkResponse.json"))
			.AnswerTo("syncRecordValuesMain", $$"""{ "recordMap": { "block": { "{{paragraphId}}": { "role": "reader", "value": { "id": "{{paragraphId}}", "type": "text", "content": ["nested-1"] } } } } }""")
			.AnswerTo("syncRecordValuesMain", NoRecords);
		var page = await client.GetPageAsync(RootPageId, new GetPageOptions { FetchCollections = false, SignFileUrls = false });

		// The first fetch asks for the 33 children the reply lacked, the second for the paragraph's child, and there is no third.
		var fetches = client.RequestsTo("syncRecordValuesMain")
			.Select(request => ((JArray)JObject.Parse(request.Body)["requests"]).Select(record => (string)record["id"]).ToArray()).ToArray();
		Assert.That(fetches, Has.Length.EqualTo(2));
		Assert.That(fetches[0], Is.EqualTo(page.GetBlock(RootPageId).Content.Where(id => id != CollectionPageId)));
		Assert.That(fetches[1], Is.EqualTo(new[] { "nested-1" }));
		Assert.That(client.Requests, Has.Length.EqualTo(3));

		// The paragraph is in the map, and what Notion did not return is there as a record withheld.
		Assert.That(page.GetBlock(paragraphId).Type, Is.EqualTo(BlockType.Text));
		Assert.That(page.Blocks.ContainsKey("nested-1"), Is.True);
		Assert.That(page.GetBlock("nested-1"), Is.Null);
	}

	/// <summary>A page Notion returns no block of, because it does not exist or may not be read, is reported as not found.</summary>
	[TestCase("""{ "recordMap": {} }""")]
	[TestCase("""{ "recordMap": { "block": {} } }""")]
	[TestCase("{}")]
	public async Task GetPageFailsForAPageNotionDoesNotReturn(string reply) {
		using var client = new ScriptedNotionClient().Answer(reply);
		await Assert.ThatAsync(
			() => client.GetPageAsync(RootPageId),
			Throws.TypeOf<NotionApiException>().With.Property(nameof(NotionApiException.StatusCode)).EqualTo(HttpStatusCode.NotFound)
		);
	}

	/// <summary>A database that may not be queried is left out of the page, unless the caller asked for the failure.</summary>
	[Test]
	public async Task ADatabaseThatCannotBeQueriedIsLeftOutUnlessAsked() {
		// Notion refuses every query, as it does for a private database on a public page.
		using var client = new ScriptedNotionClient()
			.AnswerTo("loadPageChunk", await ReadDataAsync("LoadPageChunkResponse.json"))
			.AnswerTo("queryCollection", """{ "errorId": "e1", "name": "ValidationError", "message": "Invalid input." }""", HttpStatusCode.BadRequest);

		// By default the page comes without the rows.
		var page = await client.GetPageAsync(CollectionPageId, new GetPageOptions { SignFileUrls = false });
		Assert.That(page.CollectionQueries, Is.Empty);
		Assert.That(page.GetBlock(CollectionPageId), Is.Not.Null);

		// Asked to, the call fails with what Notion said.
		await Assert.ThatAsync(
			() => client.GetPageAsync(CollectionPageId, new GetPageOptions { SignFileUrls = false, ThrowOnCollectionErrors = true }),
			Throws.TypeOf<NotionApiException>().With.Property(nameof(NotionApiException.Name)).EqualTo("ValidationError")
		);
	}

	/// <summary>Pages that rows relate to are fetched, and the pages those relate to, until none is missing.</summary>
	[Test]
	public async Task FetchRelationPagesFollowsRelationsUntilNoneIsMissing() {
		// A row relates to a second row, which Notion returns with a relation to a third.
		var map = JsonConvert.DeserializeObject<RecordMap>(
			"""
			{
				"block": { "r1": { "value": { "id": "r1", "type": "page", "parent_table": "collection", "parent_id": "c1",
					"properties": { "rel": [["‣", [["p", "r2"]]]], "title": [["One"]] } } } },
				"collection": { "c1": { "value": { "id": "c1",
					"schema": { "title": { "name": "Name", "type": "title" }, "rel": { "name": "Related", "type": "relation" } } } } }
			}
			"""
		);
		using var client = new ScriptedNotionClient()
			.Answer("""{ "recordMap": { "block": { "r2": { "value": { "id": "r2", "type": "page", "parent_table": "collection", "parent_id": "c1", "properties": { "rel": [["‣", [["p", "r3"]]]] } } } } } }""")
			.Answer("""{ "recordMap": { "block": { "r3": { "value": { "id": "r3", "type": "page", "parent_table": "collection", "parent_id": "c1", "properties": { "title": [["Three"]] } } } } } }""");
		await client.FetchRelationPagesAsync(map);

		// Each round asked for the one page that was missing, and both are in the map.
		var asked = client.Requests.Select(request => JObject.Parse(request.Body)["requests"].Select(record => (string)record["id"]).Single());
		Assert.That(asked, Is.EqualTo(new[] { "r2", "r3" }));
		Assert.That(map.GetBlock("r2"), Is.Not.Null);
		Assert.That(map.GetBlock("r3").Properties.GetText(PropertyMap.Title), Is.EqualTo("Three"));
	}

	/// <summary>A search below a page is sent as Notion's quick find sends it, and the matches are read with their highlights.</summary>
	[Test]
	public async Task ASearchBelowAPageIsSentAsQuickFindSendsIt() {
		// Notion answers with one match.
		using var client = new ScriptedNotionClient().Answer(
			"""
			{
				"results": [{ "id": "b1", "isNavigable": true, "score": 12.5,
					"highlight": { "pathText": "Recipes / Greens", "text": "Lacinato <gzkNfoUU>kale</gzkNfoUU>" } }],
				"total": 1,
				"recordMap": { "block": { "b1": { "role": "reader", "value": { "id": "b1", "type": "page" } } } }
			}
			"""
		);
		var found = await client.SearchAsync(new SearchRequest { AncestorId = "https://www.notion.so/Recipes-78fc5a4b88d74b0e824e29407e9f1ec1", Query = "kale" });

		// The request has the page's dashed ID and quick find's filters.
		Assert.That(client.Request.Path, Is.EqualTo("/api/v3/search"));
		AssertJson(
			client.Request.Body,
			"""
			{
				"type": "BlocksInAncestor",
				"source": "quick_find_public",
				"ancestorId": "78fc5a4b-88d7-4b0e-824e-29407e9f1ec1",
				"sort": { "field": "relevance" },
				"limit": 20,
				"query": "kale",
				"filters": {
					"isDeletedOnly": false,
					"isNavigableOnly": false,
					"excludeTemplates": true,
					"requireEditPermissions": false,
					"includePublicPagesWithoutExplicitAccess": true,
					"ancestors": [],
					"createdBy": [],
					"editedBy": [],
					"lastEditedTime": {},
					"createdTime": {}
				}
			}
			"""
		);

		// The match comes with its record and the text that matched.
		Assert.That(found.Total, Is.EqualTo(1));
		Assert.That(found.Results[0].Id, Is.EqualTo("b1"));
		Assert.That(found.Results[0].IsNavigable, Is.True);
		Assert.That(found.Results[0].Score, Is.EqualTo(12.5));
		Assert.That(found.Results[0].Highlight.PathText, Is.EqualTo("Recipes / Greens"));
		Assert.That(found.RecordMap.GetBlock("b1").Type, Is.EqualTo(BlockType.Page));
	}

	/// <summary>A search without a page covers a workspace, and its order can be the time of the last edit.</summary>
	[Test]
	public async Task ASearchOfAWorkspaceNamesTheWorkspaceAndTheOrder() {
		using var client = new ScriptedNotionClient().Answer("""{ "results": [], "total": 0, "recordMap": {} }""");
		var request = new SearchRequest { SpaceId = "fde5ac74-eea3-4527-8f00-4482710e1af3", Limit = 50,
			Sort = new SearchSort { Field = SearchSort.LastEdited, Direction = "desc" } };
		var found = await client.SearchAsync(request);

		// The request is quick find's search of a workspace, newest edit first.
		var body = JObject.Parse(client.Request.Body);
		Assert.That((string)body["type"], Is.EqualTo("BlocksInSpace"));
		Assert.That((string)body["source"], Is.EqualTo("quick_find"));
		Assert.That((string)body["spaceId"], Is.EqualTo("fde5ac74-eea3-4527-8f00-4482710e1af3"));
		Assert.That(body.ContainsKey("ancestorId"), Is.False);
		Assert.That((int)body["limit"], Is.EqualTo(50));
		AssertJson(body["sort"].ToString(), """{ "field": "lastEdited", "direction": "desc" }""");
		Assert.That(found.Results, Is.Empty);
	}

	/// <summary>A search says where to look.</summary>
	[Test]
	public void ASearchNeedsAPageOrAWorkspace() {
		using var client = new ScriptedNotionClient().Answer(NoRecords);
		Assert.That(() => client.SearchAsync(new SearchRequest { Query = "kale" }), Throws.ArgumentException);
		Assert.That(client.Requests, Is.Empty);
	}

	/// <summary>An error reply is raised with the status and what Notion said of the failure.</summary>
	[Test]
	public async Task AnErrorReplyIsRaisedWithWhatNotionSaid() {
		using var client = new ScriptedNotionClient()
			.Answer("""{ "errorId": "5f1c5b5e-0a4f-4bd3-9b3f-0d5c1f0e7a11", "name": "UnauthorizedError", "message": "Token was invalid or expired." }""", HttpStatusCode.Unauthorized);
		await Assert.ThatAsync(
			() => client.GetBlocksAsync(["b1"]),
			Throws.TypeOf<NotionApiException>()
				.With.Property(nameof(NotionApiException.StatusCode)).EqualTo(HttpStatusCode.Unauthorized)
				.And.Property(nameof(NotionApiException.Name)).EqualTo("UnauthorizedError")
				.And.Property(nameof(NotionApiException.ErrorId)).EqualTo("5f1c5b5e-0a4f-4bd3-9b3f-0d5c1f0e7a11")
				.And.Message.EqualTo("Token was invalid or expired.")
		);
	}

	/// <summary>An error reply that is not Notion's JSON, such as a gateway's page, is raised with its status.</summary>
	[Test]
	public async Task AnErrorReplyThatIsNotJsonKeepsItsStatus() {
		using var client = new ScriptedNotionClient().Answer("<html><body>Bad gateway</body></html>", HttpStatusCode.BadGateway);
		await Assert.ThatAsync(
			() => client.GetBlocksAsync(["b1"]),
			Throws.TypeOf<NotionApiException>()
				.With.Property(nameof(NotionApiException.StatusCode)).EqualTo(HttpStatusCode.BadGateway)
				.And.Property(nameof(NotionApiException.Name)).Null
				.And.Message.Contains("502")
		);
	}

	/// <summary>A disposed client refuses a call, since it has released its HTTP client.</summary>
	[Test]
	public async Task ADisposedClientRefusesACall() {
		var client = new ScriptedNotionClient().Answer(NoRecords);
		client.Dispose();
		await Assert.ThatAsync(() => client.GetBlocksAsync(["b1"]), Throws.TypeOf<ObjectDisposedException>());
		Assert.That(client.Requests, Is.Empty);
	}

	/// <summary>The client is a REST client itself, so an endpoint it does not cover is reached with the same session.</summary>
	[Test]
	public async Task AnEndpointTheClientDoesNotCoverIsReachedThroughItsRestCalls() {
		using var client = new ScriptedNotionClient().Answer("""{ "spaces": 2 }""");
		var reply = await client.PostAsync<JObject>("getSpaces", new JObject());
		Assert.That((int)reply["spaces"], Is.EqualTo(2));
		Assert.That(client.Request.Path, Does.EndWith("/getSpaces"));
		Assert.That(client.Request.Headers["Cookie"], Is.EqualTo("token_v2=" + ScriptedNotionClient.TokenV2));
	}

	/// <summary>Fails unless two JSON texts hold the same values, whatever the order of their members.</summary>
	/// <param name="actual">The JSON that was produced.</param>
	/// <param name="expected">The JSON that was expected.</param>
	private static void AssertJson(string actual, string expected)
		=> Assert.That(JToken.DeepEquals(JToken.Parse(actual), JToken.Parse(expected)), Is.True,
			() => $"Expected {JToken.Parse(expected)}\nbut was {JToken.Parse(actual)}");

	/// <summary>Reads a recorded reply of Notion.</summary>
	/// <param name="fileName">The name of the file under the fixture's data folder.</param>
	private static Task<string> ReadDataAsync(string fileName)
		=> File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "V3", "Data", fileName));
}
