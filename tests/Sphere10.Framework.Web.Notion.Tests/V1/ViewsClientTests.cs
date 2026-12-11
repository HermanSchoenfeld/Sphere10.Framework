// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="ViewsClient"/> refuses a call without the IDs its address needs before anything is sent, lists, fetches and deletes
/// views and view queries at their endpoints, puts only the listing values that were given into the query, and creates and changes
/// a view or a view query with a body that holds what the request gave and never the ID that travels in the address.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class ViewsClientTests {

	/// <summary>Listing without a request is refused.</summary>
	[Test]
	public async Task ListRefusesAMissingRequest() {
		// List without a request.
		using var transport = new ScriptedNotionClient();
		var client = new ViewsClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.ListAsync(null), Throws.TypeOf<ArgumentNullException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>The database, the data source, the cursor and the page size of a listing all travel in the query.</summary>
	[Test]
	public async Task ListSendsEveryQueryParameterGiven() {
		// Ask for the views of a database and a data source, from a cursor, twenty to a page.
		using var transport = new ScriptedNotionClient().Answer(
			"""
			{
				"object": "list",
				"results": [ { "object": "view", "id": "test-view-id", "type": "table", "name": "All tasks" } ],
				"has_more": true,
				"next_cursor": "next-cursor456"
			}
			"""
		);
		var client = new ViewsClient(transport);
		var request = new ListViewsRequest {
			DatabaseId = "test-database-id",
			DataSourceId = "test-data-source-id",
			StartCursor = "cursor123",
			PageSize = 20
		};
		var result = await client.ListAsync(request);

		// The one view was read and more are announced.
		Assert.That(result.Results.Select(view => view.Id), Is.EqualTo(new[] { "test-view-id" }));
		Assert.That(result.Results.Select(view => view.Name), Is.EqualTo(new[] { "All tasks" }));
		Assert.That(result.HasMore, Is.True);
		Assert.That(result.NextCursor, Is.EqualTo("next-cursor456"));

		// The call was a signed GET of the views endpoint, and its query holds the four values.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/views"));
		Assert.That(sent.Query, Is.EqualTo("?database_id=test-database-id&data_source_id=test-data-source-id&start_cursor=cursor123&page_size=20"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A listing value that is missing or empty stays out of the query while the others travel.</summary>
	[Test]
	public async Task ListLeavesMissingAndEmptyValuesOutOfTheQuery() {
		// Ask for the views of a data source, with an empty database ID and cursor and no page size.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"list","results":[],"has_more":false,"next_cursor":null}""");
		var client = new ViewsClient(transport);
		var request = new ListViewsRequest {
			DatabaseId = "",
			DataSourceId = "test-data-source-id",
			StartCursor = "",
			PageSize = null
		};
		var result = await client.ListAsync(request);

		// One request was sent, and its query holds the data source alone.
		var sent = transport.Request;
		Assert.That(result.Results, Is.Empty);
		Assert.That(sent.Path, Is.EqualTo("/v1/views"));
		Assert.That(sent.Query, Is.EqualTo("?data_source_id=test-data-source-id"));
	}

	/// <summary>Creating without a request is refused.</summary>
	[Test]
	public async Task CreateRefusesAMissingRequest() {
		// Create without a request.
		using var transport = new ScriptedNotionClient();
		var client = new ViewsClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.CreateAsync(null), Throws.TypeOf<ArgumentNullException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A view is created with a POST whose body holds the data source, the name, the layout, the database, the filter and the sorts.</summary>
	[Test]
	public async Task CreatePostsTheView() {
		// Create a table of the checked pages, sorted by name. Notion answers with the new view.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"view","id":"new-view-id","type":"table","name":"Done tasks"}""");
		var client = new ViewsClient(transport);
		var request = new CreateViewRequest {
			DataSourceId = "test-data-source-id",
			Name = "Done tasks",
			Type = ViewType.Table,
			DatabaseId = "test-database-id",
			Filter = new CheckboxFilter("Done", true),
			Sorts = new[] { new ViewSort { Property = "Name", Direction = "ascending" } }
		};
		var view = await client.CreateAsync(request);

		// The new view was read.
		Assert.That(view.Id, Is.EqualTo("new-view-id"));
		Assert.That(view.Name, Is.EqualTo("Done tasks"));

		// The call was a POST to the views endpoint without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/views"));
		Assert.That(sent.Query, Is.Empty);

		// The body holds the six members that were given, and no configuration.
		var expected = """
			{
				"data_source_id": "test-data-source-id",
				"name": "Done tasks",
				"type": "table",
				"database_id": "test-database-id",
				"filter": { "checkbox": { "equals": true }, "property": "Done" },
				"sorts": [ { "property": "Name", "direction": "ascending" } ]
			}
			""";
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Retrieving with a missing or blank view ID is refused.</summary>
	[TestCase("")]
	[TestCase("   ")]
	[TestCase(null)]
	public async Task RetrieveRefusesAMissingViewId(string viewId) {
		// The call names no view.
		using var transport = new ScriptedNotionClient();
		var client = new ViewsClient(transport);

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.RetrieveAsync(viewId),
			Throws.TypeOf<ArgumentException>().With.Message.EqualTo("viewId cannot be null or empty. (Parameter 'viewId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A view is fetched with a GET of its own address and read from the reply.</summary>
	[Test]
	public async Task RetrieveReadsTheView() {
		// Notion answers with a table view.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"view","id":"test-view-id","type":"table","name":"All tasks"}""");
		var client = new ViewsClient(transport);
		var view = await client.RetrieveAsync("test-view-id");

		// The ID, the name and the layout were read.
		Assert.That(view.Id, Is.EqualTo("test-view-id"));
		Assert.That(view.Name, Is.EqualTo("All tasks"));
		Assert.That(view.Type.ToString(), Is.EqualTo(ViewType.TableValue));

		// The call was a GET of the view without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/views/test-view-id"));
		Assert.That(sent.Query, Is.Empty);
	}

	/// <summary>Updating with a missing or blank view ID is refused.</summary>
	[TestCase("")]
	[TestCase("   ")]
	[TestCase(null)]
	public async Task UpdateRefusesAMissingViewId(string viewId) {
		// The request names no view.
		using var transport = new ScriptedNotionClient();
		var client = new ViewsClient(transport);
		var request = new UpdateViewRequest { ViewId = viewId, Name = "Open tasks" };

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.UpdateAsync(request),
			Throws.TypeOf<ArgumentException>().With.Message.EqualTo("ViewId cannot be null or empty. (Parameter 'ViewId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A view is changed with a PATCH of its own address, whose body holds the changes without the ID.</summary>
	[Test]
	public async Task UpdatePatchesTheChangesWithoutTheId() {
		// Rename the view, show the unchecked pages and sort them by name downwards. Notion answers with the changed view.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"view","id":"test-view-id","type":"table","name":"Open tasks"}""");
		var client = new ViewsClient(transport);
		var request = new UpdateViewRequest {
			ViewId = "test-view-id",
			Name = "Open tasks",
			Filter = new CheckboxFilter("Done", false),
			Sorts = new[] { new UpdateViewSort { Property = "Name", Direction = "descending" } }
		};
		var view = await client.UpdateAsync(request);

		// The changed view was read.
		Assert.That(view.Id, Is.EqualTo("test-view-id"));
		Assert.That(view.Name, Is.EqualTo("Open tasks"));

		// The call was a PATCH of the view without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Patch));
		Assert.That(sent.Path, Is.EqualTo("/v1/views/test-view-id"));
		Assert.That(sent.Query, Is.Empty);

		// The body holds the three members that were given. The ID and the configuration stay out.
		var expected = """
			{
				"name": "Open tasks",
				"filter": { "checkbox": { "equals": false }, "property": "Done" },
				"sorts": [ { "property": "Name", "direction": "descending" } ]
			}
			""";
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Deleting with a missing or blank view ID is refused.</summary>
	[TestCase("")]
	[TestCase("   ")]
	[TestCase(null)]
	public async Task DeleteRefusesAMissingViewId(string viewId) {
		// The call names no view.
		using var transport = new ScriptedNotionClient();
		var client = new ViewsClient(transport);

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.DeleteAsync(viewId),
			Throws.TypeOf<ArgumentException>().With.Message.EqualTo("viewId cannot be null or empty. (Parameter 'viewId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A view is deleted with a DELETE of its own address, and the deleted view is read from the reply.</summary>
	[Test]
	public async Task DeleteReadsTheDeletedView() {
		// Notion answers with the view it deleted.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"view","id":"test-view-id","type":"table","name":"All tasks"}""");
		var client = new ViewsClient(transport);
		var view = await client.DeleteAsync("test-view-id");

		// The deleted view was read.
		Assert.That(view.Id, Is.EqualTo("test-view-id"));
		Assert.That(view.Name, Is.EqualTo("All tasks"));

		// The call was a DELETE of the view without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Delete));
		Assert.That(sent.Path, Is.EqualTo("/v1/views/test-view-id"));
		Assert.That(sent.Query, Is.Empty);
	}

	/// <summary>Creating a query with a missing or blank view ID is refused.</summary>
	[TestCase("")]
	[TestCase("   ")]
	[TestCase(null)]
	public async Task CreateQueryRefusesAMissingViewId(string viewId) {
		// The request names no view.
		using var transport = new ScriptedNotionClient();
		var client = new ViewsClient(transport);
		var request = new CreateViewQueryRequest { ViewId = viewId, PageSize = 50 };

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.CreateQueryAsync(request),
			Throws.TypeOf<ArgumentException>().With.Message.EqualTo("ViewId cannot be null or empty. (Parameter 'ViewId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A view query is created with a POST under the view, whose body holds the page size without the view's ID.</summary>
	[Test]
	public async Task CreateQueryPostsThePageSizeWithoutTheViewId() {
		// Notion answers with a query that found two pages.
		using var transport = new ScriptedNotionClient().Answer(
			"""
			{
				"object": "view_query",
				"id": "test-query-id",
				"view_id": "test-view-id",
				"expires_at": "2042-11-29T10:30:00.000Z",
				"total_count": 2,
				"results": [ { "object": "page", "id": "page-1" }, { "object": "page", "id": "page-2" } ],
				"next_cursor": null,
				"has_more": false
			}
			"""
		);
		var client = new ViewsClient(transport);
		var query = await client.CreateQueryAsync(new CreateViewQueryRequest { ViewId = "test-view-id", PageSize = 50 });

		// The query, its count and its two page references were read.
		Assert.That(query.Id, Is.EqualTo("test-query-id"));
		Assert.That(query.ViewId, Is.EqualTo("test-view-id"));
		Assert.That(query.TotalCount, Is.EqualTo(2));
		Assert.That(query.Results.Select(page => page.Id), Is.EqualTo(new[] { "page-1", "page-2" }));
		Assert.That(query.HasMore, Is.False);
		Assert.That(query.NextCursor, Is.Null);

		// The call was a POST to the queries of the view without a query string, and its body holds the page size alone.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/views/test-view-id/queries"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(JToken.DeepEquals(JToken.Parse("""{"page_size":50}"""), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Fetching query results with a missing or blank query ID is refused.</summary>
	[TestCase("")]
	[TestCase("   ")]
	[TestCase(null)]
	public async Task GetQueryResultsRefusesAMissingQueryId(string queryId) {
		// The request names a view and no query.
		using var transport = new ScriptedNotionClient();
		var client = new ViewsClient(transport);
		var request = new GetViewQueryResultsRequest { ViewId = "test-view-id", QueryId = queryId };

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.GetQueryResultsAsync(request),
			Throws.TypeOf<ArgumentException>().With.Message.EqualTo("QueryId cannot be null or empty. (Parameter 'QueryId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A page of query results is fetched with a GET of the query under its view, with the cursor and the page size in the query string.</summary>
	[Test]
	public async Task GetQueryResultsSendsTheCursorAndThePageSize() {
		// Ask for ten results from a cursor.
		using var transport = new ScriptedNotionClient().Answer(
			"""{"object":"list","results":[{"object":"page","id":"page-3"}],"has_more":false,"next_cursor":null}"""
		);
		var client = new ViewsClient(transport);
		var request = new GetViewQueryResultsRequest {
			ViewId = "test-view-id",
			QueryId = "test-query-id",
			StartCursor = "cursor123",
			PageSize = 10
		};
		var result = await client.GetQueryResultsAsync(request);

		// The one page reference was read and the list is complete.
		Assert.That(result.Results.Select(page => page.Id), Is.EqualTo(new[] { "page-3" }));
		Assert.That(result.HasMore, Is.False);
		Assert.That(result.NextCursor, Is.Null);

		// The call was a GET of the query under its view, and its query string holds the two values.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/views/test-view-id/queries/test-query-id"));
		Assert.That(sent.Query, Is.EqualTo("?start_cursor=cursor123&page_size=10"));
	}

	/// <summary>A cursor and a page size that were not given stay out of the query string.</summary>
	[Test]
	public async Task GetQueryResultsLeavesMissingValuesOutOfTheQuery() {
		// Ask for the first page of results at Notion's page size.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"list","results":[],"has_more":false,"next_cursor":null}""");
		var client = new ViewsClient(transport);
		var result = await client.GetQueryResultsAsync(new GetViewQueryResultsRequest { ViewId = "test-view-id", QueryId = "test-query-id" });

		// One request was sent, without a query string.
		var sent = transport.Request;
		Assert.That(result.Results, Is.Empty);
		Assert.That(sent.Path, Is.EqualTo("/v1/views/test-view-id/queries/test-query-id"));
		Assert.That(sent.Query, Is.Empty);
	}

	/// <summary>Deleting a query with a missing or blank query ID is refused.</summary>
	[TestCase("")]
	[TestCase("   ")]
	[TestCase(null)]
	public async Task DeleteQueryRefusesAMissingQueryId(string queryId) {
		// The request names a view and no query.
		using var transport = new ScriptedNotionClient();
		var client = new ViewsClient(transport);
		var request = new DeleteViewQueryRequest { ViewId = "test-view-id", QueryId = queryId };

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.DeleteQueryAsync(request),
			Throws.TypeOf<ArgumentException>().With.Message.EqualTo("QueryId cannot be null or empty. (Parameter 'QueryId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A view query is deleted with a DELETE of the query under its view, and Notion's confirmation is read.</summary>
	[Test]
	public async Task DeleteQueryReadsTheConfirmation() {
		// Notion confirms the deletion.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"view_query","id":"test-query-id","deleted":true}""");
		var client = new ViewsClient(transport);
		var deleted = await client.DeleteQueryAsync(new DeleteViewQueryRequest { ViewId = "test-view-id", QueryId = "test-query-id" });

		// The confirmation was read.
		Assert.That(deleted.Id, Is.EqualTo("test-query-id"));
		Assert.That(deleted.Deleted, Is.True);

		// The call was a DELETE of the query under its view without a query string.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Delete));
		Assert.That(sent.Path, Is.EqualTo("/v1/views/test-view-id/queries/test-query-id"));
		Assert.That(sent.Query, Is.Empty);
	}
}
