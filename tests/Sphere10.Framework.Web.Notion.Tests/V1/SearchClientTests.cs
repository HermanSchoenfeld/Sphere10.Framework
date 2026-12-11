// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="SearchClient"/> posts a search to the search endpoint with the integration's token and the API version, writes the
/// values that were given into the body under Notion's names, and reads each result of Notion's recorded reply as the object it
/// names. The first case follows the search test of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class SearchClientTests {

	/// <summary>A search is sent with a POST, and its results are read as a data source and a page.</summary>
	[Test]
	public async Task SearchReadsEachResultAsItsObject() {
		// Notion answers a sorted search with a recorded data source and one of its pages.
		var json = await File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "V1", "Data", "search", "SearchResponse.json"));
		using var transport = new ScriptedNotionClient().Answer(json);
		var client = new SearchClient(transport);
		var request = new SearchRequest {
			Query = "External tasks",
			Sort = new SearchSort { Direction = SearchDirection.Ascending, Timestamp = "last_edited_time" }
		};
		var results = (await client.SearchAsync(request)).Results;

		// The first result is the data source, and the second is a page of the database with its one property.
		Assert.That(results, Has.Count.EqualTo(2));
		Assert.That(results[0].Object, Is.EqualTo(ObjectType.DataSource));
		Assert.That(results[1].Object, Is.EqualTo(ObjectType.Page));
		var page = (Page)results[1];
		Assert.That(page.InTrash, Is.False);
		Assert.That(page.Properties, Has.Count.EqualTo(1));
		Assert.That(page.Parent, Is.InstanceOf<DatabaseParent>());
		Assert.That(((DatabaseParent)page.Parent).DatabaseId, Is.EqualTo("e6c6f8ff-c70e-4970-91ba-98f03e0d7fc6"));

		// The call was a signed POST to the search endpoint without a query string.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/search"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));

		// The body holds the query text and the order, and the filter and the paging values that were not given stayed out of it.
		var expected = JToken.Parse("""{"query":"External tasks","sort":{"direction":"ascending","timestamp":"last_edited_time"}}""");
		Assert.That(JToken.DeepEquals(expected, JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>The filter, the cursor and the page size of a search travel in the body under Notion's names.</summary>
	[Test]
	public async Task SearchSendsTheFilterAndThePagingValuesGiven() {
		// Search the data sources alone from a cursor, fifty to a page, in Notion's own order.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"list","results":[],"next_cursor":null,"has_more":false}""");
		var client = new SearchClient(transport);
		var request = new SearchRequest {
			Query = "tasks",
			Filter = new SearchFilter { Value = SearchObjectType.DataSource },
			StartCursor = "cursor123",
			PageSize = 50
		};
		var results = (await client.SearchAsync(request)).Results;

		// The empty page was read.
		Assert.That(results, Is.Empty);

		// The call was a POST to the search endpoint without a query string.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/search"));
		Assert.That(sent.Query, Is.Empty);

		// The body holds the four values, the filter as the kind of object beside the property it applies to. The order is not in it.
		var expected = JToken.Parse("""{"query":"tasks","filter":{"value":"data_source","property":"object"},"start_cursor":"cursor123","page_size":50}""");
		Assert.That(JToken.DeepEquals(expected, JToken.Parse(sent.Body)), Is.True, sent.Body);
	}
}
