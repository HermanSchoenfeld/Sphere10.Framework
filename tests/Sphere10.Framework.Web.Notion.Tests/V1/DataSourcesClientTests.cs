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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="DataSourcesClient"/> refuses a request without what it needs before anything is sent, fetches a data source and its
/// templates from their endpoints, puts only the paging values that were given into the query, and hands the caller's cancellation
/// to the transport. It creates, changes and queries a data source with a body that holds what the request gave and never the ID
/// that travels in the address. The retrieve and template cases follow the data source tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class DataSourcesClientTests {

	/// <summary>Retrieving without a request is refused.</summary>
	[Test]
	public async Task RetrieveRefusesAMissingRequest() {
		// Retrieve without a request.
		using var transport = new ScriptedNotionClient();
		var client = new DataSourcesClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.RetrieveAsync(null), Throws.TypeOf<ArgumentNullException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Retrieving with a missing or blank data source ID is refused.</summary>
	[TestCase("")]
	[TestCase("   ")]
	[TestCase(null)]
	public async Task RetrieveRefusesAMissingDataSourceId(string dataSourceId) {
		// The request names no data source.
		using var transport = new ScriptedNotionClient();
		var client = new DataSourcesClient(transport);
		var request = new RetrieveDataSourceRequest { DataSourceId = dataSourceId };

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.RetrieveAsync(request),
			Throws.TypeOf<ArgumentException>().With.Message.EqualTo("DataSourceId cannot be null or empty. (Parameter 'DataSourceId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A data source is fetched with a GET of its own address and read from the reply.</summary>
	[Test]
	public async Task RetrieveReadsTheDataSource() {
		// Notion answers with a titled data source.
		using var transport = new ScriptedNotionClient().Answer(
			"""
			{
				"object": "data_source",
				"id": "test-data-source-id",
				"title": [ { "type": "text", "text": { "content": "Test Data Source" } } ]
			}
			"""
		);
		var client = new DataSourcesClient(transport);
		var request = new RetrieveDataSourceRequest { DataSourceId = "test-data-source-id" };
		var dataSource = await client.RetrieveAsync(request);

		// The ID and the title were read.
		Assert.That(dataSource.Id, Is.EqualTo("test-data-source-id"));
		Assert.That(dataSource.Title.OfType<RichTextText>().Single().Text.Content, Is.EqualTo("Test Data Source"));

		// The call was a signed GET of the data source without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/data_sources/test-data-source-id"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Creating without a request is refused.</summary>
	[Test]
	public async Task CreateRefusesAMissingRequest() {
		// Create without a request.
		using var transport = new ScriptedNotionClient();
		var client = new DataSourcesClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.CreateAsync(null), Throws.TypeOf<ArgumentNullException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A data source is created with a POST whose body holds the parent database, the title and the property schema.</summary>
	[Test]
	public async Task CreatePostsTheParentTheTitleAndTheProperties() {
		// Add a data source with a title property and an empty title to a database. Notion answers with the new data source.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"data_source","id":"new-data-source-id"}""");
		var client = new DataSourcesClient(transport);
		var request = new CreateDataSourceRequest {
			Parent = new DatabaseParentRequest { DatabaseId = "test-database-id" },
			Properties = new Dictionary<string, DataSourcePropertyConfigRequest> {
				["name"] = new TitleDataSourcePropertyConfigRequest { Title = new Dictionary<string, object>() }
			},
			Title = new List<RichTextBaseInput>()
		};
		var dataSource = await client.CreateAsync(request);

		// The new data source was read.
		Assert.That(dataSource.Id, Is.EqualTo("new-data-source-id"));

		// The call was a POST to the data sources endpoint without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/data_sources"));
		Assert.That(sent.Query, Is.Empty);

		// The body holds the three members that were given, and no icon.
		var expected = """
			{
				"parent": { "type": "database_id", "database_id": "test-database-id" },
				"properties": { "name": { "type": "title", "title": {} } },
				"title": []
			}
			""";
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Updating without a request is refused.</summary>
	[Test]
	public async Task UpdateRefusesAMissingRequest() {
		// Update without a request.
		using var transport = new ScriptedNotionClient();
		var client = new DataSourcesClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.UpdateAsync(null), Throws.TypeOf<ArgumentNullException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A data source is changed with a PATCH of its own address, whose body holds the changes and both trash flags without the ID.</summary>
	[Test]
	public async Task UpdatePatchesTheChangesWithoutTheId() {
		// Rename a property and move the data source to the trash. Notion answers with the data source in the trash.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"data_source","id":"test-data-source-id","in_trash":true}""");
		var client = new DataSourcesClient(transport);
		var request = new UpdateDataSourceRequest {
			DataSourceId = "test-data-source-id",
			Properties = new Dictionary<string, IUpdatePropertyConfigurationRequest> {
				["status"] = new UpdatePropertyConfigurationRequest<CheckboxDataSourcePropertyConfigRequest> { Name = "Done" }
			},
			InTrash = true
		};
		var dataSource = await client.UpdateAsync(request);

		// The changed data source was read.
		Assert.That(dataSource.Id, Is.EqualTo("test-data-source-id"));
		Assert.That(dataSource.InTrash, Is.True);

		// The call was a PATCH of the data source without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Patch));
		Assert.That(sent.Path, Is.EqualTo("/v1/data_sources/test-data-source-id"));
		Assert.That(sent.Query, Is.Empty);

		// The body holds the renamed property and the two trash flags, which are always sent. The ID, the title, the icon and the parent stay out.
		var expected = """{"properties":{"status":{"name":"Done"}},"in_trash":true,"archived":false}""";
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Listing templates without a request is refused.</summary>
	[Test]
	public async Task ListTemplatesRefusesAMissingRequest() {
		// List without a request.
		using var transport = new ScriptedNotionClient();
		var client = new DataSourcesClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.ListDataSourceTemplatesAsync(null), Throws.TypeOf<ArgumentNullException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Listing templates with a missing or blank data source ID is refused.</summary>
	[TestCase("")]
	[TestCase("   ")]
	[TestCase(null)]
	public async Task ListTemplatesRefusesAMissingDataSourceId(string dataSourceId) {
		// The request names no data source.
		using var transport = new ScriptedNotionClient();
		var client = new DataSourcesClient(transport);
		var request = new ListDataSourceTemplatesRequest { DataSourceId = dataSourceId };

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.ListDataSourceTemplatesAsync(request),
			Throws.TypeOf<ArgumentException>().With.Message.EqualTo("DataSourceId cannot be null or empty. (Parameter 'DataSourceId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A request with only a data source ID fetches the templates without a query and reads them from the reply.</summary>
	[Test]
	public async Task ListTemplatesReadsTheTemplates() {
		// Notion answers with a default and a custom template.
		using var transport = new ScriptedNotionClient().Answer(
			"""
			{
				"templates": [
					{ "id": "template-1", "name": "Default Template", "is_default": true },
					{ "id": "template-2", "name": "Custom Template", "is_default": false }
				],
				"has_more": false,
				"next_cursor": null
			}
			"""
		);
		var client = new DataSourcesClient(transport);
		var result = await client.ListDataSourceTemplatesAsync(new ListDataSourceTemplatesRequest { DataSourceId = "test-data-source-id" });

		// Both templates were read and the list is complete.
		var templates = result.Templates.ToArray();
		Assert.That(templates.Select(template => template.Id), Is.EqualTo(new[] { "template-1", "template-2" }));
		Assert.That(templates.Select(template => template.Name), Is.EqualTo(new[] { "Default Template", "Custom Template" }));
		Assert.That(templates.Select(template => template.IsDefault), Is.EqualTo(new[] { true, false }));
		Assert.That(result.HasMore, Is.False);
		Assert.That(result.NextCursor, Is.Null);

		// The call was a signed GET of the templates, and the three values that were not given stayed out of the address.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/data_sources/test-data-source-id/templates"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>The name, the cursor and the page size of a request all travel in the query.</summary>
	[Test]
	public async Task ListTemplatesSendsEveryQueryParameterGiven() {
		// Ask for one named template, from a cursor, fifty to a page.
		using var transport = new ScriptedNotionClient().Answer(
			"""
			{
				"templates": [ { "id": "template-1", "name": "Custom Template", "is_default": false } ],
				"has_more": true,
				"next_cursor": "next-cursor456"
			}
			"""
		);
		var client = new DataSourcesClient(transport);
		var request = new ListDataSourceTemplatesRequest {
			DataSourceId = "test-data-source-id",
			Name = "Custom Template",
			StartCursor = "cursor123",
			PageSize = 50
		};
		var result = await client.ListDataSourceTemplatesAsync(request);

		// The one template was read and more are announced.
		Assert.That(result.Templates.Count(), Is.EqualTo(1));
		Assert.That(result.HasMore, Is.True);
		Assert.That(result.NextCursor, Is.EqualTo("next-cursor456"));

		// One request was sent, and its query holds the three values.
		var sent = transport.Request;
		Assert.That(sent.Path, Is.EqualTo("/v1/data_sources/test-data-source-id/templates"));
		Assert.That(sent.Query, Is.EqualTo("?name=Custom+Template&start_cursor=cursor123&page_size=50"));
	}

	/// <summary>A reply without templates is read as an empty list.</summary>
	[Test]
	public async Task ListTemplatesReadsAnEmptyList() {
		// Notion answers that the data source has no templates.
		using var transport = new ScriptedNotionClient().Answer("""{"templates":[],"has_more":false,"next_cursor":null}""");
		var client = new DataSourcesClient(transport);
		var result = await client.ListDataSourceTemplatesAsync(new ListDataSourceTemplatesRequest { DataSourceId = "test-data-source-id" });

		// The list is empty and complete.
		Assert.That(result.Templates, Is.Empty);
		Assert.That(result.HasMore, Is.False);
		Assert.That(result.NextCursor, Is.Null);
		Assert.That(transport.Request.Path, Is.EqualTo("/v1/data_sources/test-data-source-id/templates"));
	}

	/// <summary>A page size that was not given stays out of the query while the other values travel.</summary>
	[Test]
	public async Task ListTemplatesLeavesAMissingPageSizeOutOfTheQuery() {
		// Ask with a name and a cursor, and no page size.
		using var transport = new ScriptedNotionClient().Answer("""{"templates":[],"has_more":false,"next_cursor":null}""");
		var client = new DataSourcesClient(transport);
		var request = new ListDataSourceTemplatesRequest {
			DataSourceId = "test-data-source-id",
			Name = "Test Template",
			StartCursor = "cursor123",
			PageSize = null
		};
		var result = await client.ListDataSourceTemplatesAsync(request);

		// One request was sent, and its query holds the name and the cursor alone.
		var sent = transport.Request;
		Assert.That(result.Templates, Is.Empty);
		Assert.That(sent.Path, Is.EqualTo("/v1/data_sources/test-data-source-id/templates"));
		Assert.That(sent.Query, Is.EqualTo("?name=Test+Template&start_cursor=cursor123"));
	}

	/// <summary>The caller's cancellation reaches the transport, so a cancelled call sends nothing.</summary>
	[Test]
	public async Task ListTemplatesHandsTheCancellationToTheTransport() {
		// The caller has already given up, and Notion would answer.
		using var transport = new ScriptedNotionClient().Answer("""{"templates":[],"has_more":false,"next_cursor":null}""");
		var client = new DataSourcesClient(transport);
		using var cancellation = new CancellationTokenSource();
		cancellation.Cancel();

		// The call ends as cancelled and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.ListDataSourceTemplatesAsync(new ListDataSourceTemplatesRequest { DataSourceId = "test-data-source-id" }, cancellation.Token),
			Throws.InstanceOf<OperationCanceledException>()
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Querying without a request is refused.</summary>
	[Test]
	public async Task QueryRefusesAMissingRequest() {
		// Query without a request.
		using var transport = new ScriptedNotionClient();
		var client = new DataSourcesClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.QueryAsync(null), Throws.TypeOf<ArgumentNullException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A query posts its sorts, filter and page in the body, and names each property to return in the query string.</summary>
	[Test]
	public async Task QueryPostsTheBodyAndNamesThePropertiesInTheQuery() {
		// Ask for the unchecked pages in the trash, latest edit first, twenty-five to a page from a cursor, with two of their properties.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"list","results":[],"has_more":true,"next_cursor":"next-cursor456"}""");
		var client = new DataSourcesClient(transport);
		var request = new QueryDataSourceRequest {
			DataSourceId = "test-data-source-id",
			FilterProperties = new[] { "title", "status" },
			Sorts = new[] { new Sort { Timestamp = Timestamp.LastEditedTime, Direction = Direction.Descending } },
			Filter = new CheckboxFilter("Done", false),
			StartCursor = "cursor123",
			PageSize = 25,
			InTrash = true,
			ResultType = QueryResultType.Page
		};
		var result = await client.QueryAsync(request);

		// The empty page was read and more are announced.
		Assert.That(result.Results, Is.Empty);
		Assert.That(result.HasMore, Is.True);
		Assert.That(result.NextCursor, Is.EqualTo("next-cursor456"));

		// The call was a POST to the query endpoint of the data source, with one query parameter for each property to return.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/data_sources/test-data-source-id/query"));
		Assert.That(sent.Query, Is.EqualTo("?filter_properties=title&filter_properties=status"));

		// The body holds the six members that were given. The ID and the properties to return stay out.
		var expected = """
			{
				"sorts": [ { "timestamp": "last_edited_time", "direction": "descending" } ],
				"filter": { "checkbox": { "equals": false }, "property": "Done" },
				"start_cursor": "cursor123",
				"page_size": 25,
				"in_trash": true,
				"result_type": "page"
			}
			""";
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>A query that only names its data source posts an empty object and has no query string.</summary>
	[Test]
	public async Task QueryPostsAnEmptyBodyWhenNothingIsGiven() {
		// Ask for everything the data source holds.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"list","results":[],"has_more":false,"next_cursor":null}""");
		var client = new DataSourcesClient(transport);
		var result = await client.QueryAsync(new QueryDataSourceRequest { DataSourceId = "test-data-source-id" });

		// The empty page was read and the list is complete.
		Assert.That(result.Results, Is.Empty);
		Assert.That(result.HasMore, Is.False);

		// One POST was sent, without a query and with an empty object as its body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/data_sources/test-data-source-id/query"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(JToken.DeepEquals(JToken.Parse("{}"), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}
}
