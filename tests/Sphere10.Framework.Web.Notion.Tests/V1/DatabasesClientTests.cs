// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="DatabasesClient"/> refuses a call without what it needs before anything is sent, fetches a database from its own
/// address, and creates and changes a database with a body that holds what the request gave and never the ID that travels in the
/// address.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class DatabasesClientTests {

	/// <summary>Retrieving with a missing or blank database ID is refused.</summary>
	[TestCase("")]
	[TestCase("   ")]
	[TestCase(null)]
	public async Task RetrieveRefusesAMissingDatabaseId(string databaseId) {
		// The call names no database.
		using var transport = new ScriptedNotionClient();
		var client = new DatabasesClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.RetrieveAsync(databaseId), Throws.InstanceOf<ArgumentException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A database is fetched with a GET of its own address and read from the reply.</summary>
	[Test]
	public async Task RetrieveReadsTheDatabase() {
		// Notion answers with an inline database.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"database","id":"test-database-id","is_inline":true}""");
		var client = new DatabasesClient(transport);
		var database = await client.RetrieveAsync("test-database-id");

		// The ID and the inline display were read.
		Assert.That(database.Id, Is.EqualTo("test-database-id"));
		Assert.That(database.IsInline, Is.True);

		// The call was a signed GET of the database without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/databases/test-database-id"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Creating without a request is refused.</summary>
	[Test]
	public async Task CreateRefusesAMissingRequest() {
		// Create without a request.
		using var transport = new ScriptedNotionClient();
		var client = new DatabasesClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.CreateAsync(null), Throws.TypeOf<ArgumentNullException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Creating a database without a parent is refused.</summary>
	[Test]
	public async Task CreateRefusesAMissingParent() {
		// The request says nothing about where the database goes.
		using var transport = new ScriptedNotionClient();
		var client = new DatabasesClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.CreateAsync(new DatabasesCreateRequest()), Throws.TypeOf<ArgumentNullException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A database is created with a POST whose body holds the parent page, the title, the description, the inline display and the first data source.</summary>
	[Test]
	public async Task CreatePostsTheParentAndTheInitialDataSource() {
		// Create an inline database under a page, with an empty title and description and a title property. Notion answers with the new database.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"database","id":"new-database-id","is_inline":true}""");
		var client = new DatabasesClient(transport);
		var request = new DatabasesCreateRequest {
			Parent = new PageParentOfDatabaseRequest { PageId = "test-page-id" },
			Title = new List<RichTextBaseInput>(),
			Description = new List<RichTextBaseInput>(),
			IsInline = true,
			InitialDataSource = new InitialDataSourceRequest {
				Properties = new Dictionary<string, DataSourcePropertyConfigRequest> {
					["name"] = new TitleDataSourcePropertyConfigRequest { Title = new Dictionary<string, object>() }
				}
			}
		};
		var database = await client.CreateAsync(request);

		// The new database was read.
		Assert.That(database.Id, Is.EqualTo("new-database-id"));
		Assert.That(database.IsInline, Is.True);

		// The call was a POST to the databases endpoint without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/databases"));
		Assert.That(sent.Query, Is.Empty);

		// The body holds the five members that were given, and neither an icon nor a cover.
		var expected = """
			{
				"parent": { "type": "page_id", "page_id": "test-page-id" },
				"title": [],
				"description": [],
				"is_inline": true,
				"initial_data_source": { "properties": { "name": { "type": "title", "title": {} } } }
			}
			""";
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Updating without a request is refused.</summary>
	[Test]
	public async Task UpdateRefusesAMissingRequest() {
		// Update without a request.
		using var transport = new ScriptedNotionClient();
		var client = new DatabasesClient(transport);

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.UpdateAsync(null), Throws.TypeOf<ArgumentNullException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Updating with a missing database ID is refused.</summary>
	[TestCase("")]
	[TestCase(null)]
	public async Task UpdateRefusesAMissingDatabaseId(string databaseId) {
		// The request names no database.
		using var transport = new ScriptedNotionClient();
		var client = new DatabasesClient(transport);
		var request = new DatabasesUpdateRequest { DatabaseId = databaseId, IsLocked = true };

		// The call fails before anything is sent.
		await Assert.ThatAsync(async () => await client.UpdateAsync(request), Throws.InstanceOf<ArgumentException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A database is changed with a PATCH of its own address, whose body holds the changes without the ID.</summary>
	[Test]
	public async Task UpdatePatchesTheChangesWithoutTheId() {
		// Clear the title and the description, lock the database, show it inline, keep it out of the trash and move it to the workspace.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"database","id":"test-database-id","is_locked":true}""");
		var client = new DatabasesClient(transport);
		var request = new DatabasesUpdateRequest {
			DatabaseId = "test-database-id",
			Title = new List<RichTextBaseInput>(),
			InTrash = false,
			IsInline = true,
			Description = new List<RichTextBaseInput>(),
			IsLocked = true,
			Parent = new WorkspaceParentOfDatabaseRequest()
		};
		var database = await client.UpdateAsync(request);

		// The changed database was read.
		Assert.That(database.Id, Is.EqualTo("test-database-id"));
		Assert.That(database.IsLocked, Is.True);

		// The call was a PATCH of the database without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Patch));
		Assert.That(sent.Path, Is.EqualTo("/v1/databases/test-database-id"));
		Assert.That(sent.Query, Is.Empty);

		// The body holds the six members that were given, a false one included. The ID, the icon and the cover stay out.
		var expected = """
			{
				"title": [],
				"in_trash": false,
				"is_inline": true,
				"description": [],
				"is_locked": true,
				"parent": { "type": "workspace", "workspace": true }
			}
			""";
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}
}
