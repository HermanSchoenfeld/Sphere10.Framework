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
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="DataSourcesClient"/> refuses a request without a data source ID before anything is sent, fetches a data source and its
/// templates from their endpoints, puts only the paging values that were given into the query, and hands the caller's cancellation
/// to the transport. The cases follow the data source tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class DataSourcesClientTests {

	/// <summary>Retrieving without a request is refused.</summary>
	[Test]
	public async Task RetrieveRefusesAMissingRequest() {
		// Retrieve without a request.
		using var transport = new ScriptedNotionRestClient();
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
		using var transport = new ScriptedNotionRestClient();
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
		using var transport = new ScriptedNotionRestClient().Answer(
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
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.DataSourcesApiUrls.Retrieve(request)));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Listing templates without a request is refused.</summary>
	[Test]
	public async Task ListTemplatesRefusesAMissingRequest() {
		// List without a request.
		using var transport = new ScriptedNotionRestClient();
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
		using var transport = new ScriptedNotionRestClient();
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
		using var transport = new ScriptedNotionRestClient().Answer(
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
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>The name, the cursor and the page size of a request all travel in the query.</summary>
	[Test]
	public async Task ListTemplatesSendsEveryQueryParameterGiven() {
		// Ask for one named template, from a cursor, fifty to a page.
		using var transport = new ScriptedNotionRestClient().Answer(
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
		using var transport = new ScriptedNotionRestClient().Answer("""{"templates":[],"has_more":false,"next_cursor":null}""");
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
		using var transport = new ScriptedNotionRestClient().Answer("""{"templates":[],"has_more":false,"next_cursor":null}""");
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
		using var transport = new ScriptedNotionRestClient().Answer("""{"templates":[],"has_more":false,"next_cursor":null}""");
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
}
