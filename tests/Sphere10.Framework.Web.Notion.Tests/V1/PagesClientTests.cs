// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="PagesClient"/> sends each call to its page endpoint with the integration's token and the API version, writes the
/// parameters of a call to the address, the query and the body under Notion's names, reads Notion's recorded replies as pages,
/// property items and Markdown, and refuses to create a page without its parameters, parent or properties. The cases follow the page
/// tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class PagesClientTests {

	/// <summary>The page the recorded replies describe.</summary>
	private const string PageId = "251d2b5f-268c-4de2-afe9-c71ff92ca95c";

	/// <summary>The ID of the recorded page's "In stock" property.</summary>
	private const string InStockPropertyId = "{>U;";

	/// <summary>Notion's reply for the "In stock" property item, a checked box.</summary>
	private const string InStockPropertyItemReply = """{"object":"property_item","id":"{>U;","type":"checkbox","checkbox":true}""";

	/// <summary>Notion's reply for the Markdown of the recorded page.</summary>
	private const string MarkdownReply = """{"object":"page_markdown","id":"251d2b5f-268c-4de2-afe9-c71ff92ca95c","markdown":"# Avocado","truncated":false}""";

	/// <summary>A page is fetched with a GET and read with its address, parent and trash state.</summary>
	[Test]
	public async Task RetrieveReadsThePage() {
		// Notion answers with a recorded page of a database.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("PageObjectShouldHaveUrlPropertyResponse.json"));
		var client = new PagesClient(transport);
		var page = await client.RetrieveAsync(PageId);

		// The page was read with its database parent.
		Assert.That(page.Url, Is.EqualTo("https://www.notion.so/Avocado-251d2b5f268c4de2afe9c71ff92ca95c"));
		Assert.That(page.Id, Is.EqualTo(PageId));
		Assert.That(page.Parent.Type, Is.EqualTo(ParentTypes.Database));
		Assert.That(((DatabaseParent)page.Parent).DatabaseId, Is.EqualTo("48f8fee9-cd79-4180-bc2f-ec0398253067"));
		Assert.That(page.InTrash, Is.False);

		// The call was a signed GET of the page.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/pages/" + PageId));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A page is created with a POST, and the new page is read from the reply.</summary>
	[Test]
	public async Task CreateReadsTheNewPage() {
		// Create a titled page in a database.
		var databaseId = "3c357473-a281-49a4-88c0-10d2b245a589";
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("CreatePageResponse.json"));
		var client = new PagesClient(transport);
		var parameters = PagesCreateParametersBuilder
			.Create(new DatabaseParentRequest { DatabaseId = databaseId })
			.AddProperty("Name", new TitlePropertyValue { Title = new List<RichTextBase> { new RichTextText { Text = new Text { Content = "Test" } } } })
			.Build();
		var page = await client.CreateAsync(parameters);

		// The new page has its one property and the database as its parent.
		Assert.That(page.Id, Is.Not.Null.And.Not.Empty);
		Assert.That(page.Url, Is.Not.Null.And.Not.Empty);
		Assert.That(page.Properties.Keys, Is.EqualTo(new[] { "Name" }));
		Assert.That(page.InTrash, Is.False);
		Assert.That(((DatabaseParent)page.Parent).DatabaseId, Is.EqualTo(databaseId));

		// The call was a signed POST to the pages endpoint.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/pages"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Every member of the parameters of a new page is written to the body under Notion's name for it.</summary>
	[Test]
	public async Task CreatePostsEveryMemberUnderNotionsName() {
		// Give every member a value, although Notion takes a template only without blocks and Markdown.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("CreatePageResponse.json"));
		var client = new PagesClient(transport);
		var parameters = new PagesCreateParameters {
			Parent = new PageParentRequest { PageId = PageId },
			Properties = new Dictionary<string, PropertyValue>(),
			Children = new List<IBlock>(),
			Icon = new EmojiPageIconRequest { Emoji = "\U0001F951" },
			Cover = new ExternalPageCoverRequest { External = new ExternalPageCoverRequest.Info { Url = "https://example.com/cover.png" } },
			Markdown = "# Avocado",
			Template = new DefaultPageTemplate { Timezone = "Australia/Brisbane" },
			Position = new PageStartPosition()
		};
		await client.CreateAsync(parameters);

		// The call was a POST to the pages endpoint whose body holds the eight members and nothing else.
		var sent = transport.Request;
		var expected = """
			{
				"parent": { "type": "page_id", "page_id": "251d2b5f-268c-4de2-afe9-c71ff92ca95c" },
				"properties": {},
				"children": [],
				"icon": { "type": "emoji", "emoji": "🥑" },
				"cover": { "type": "external", "external": { "url": "https://example.com/cover.png" } },
				"markdown": "# Avocado",
				"template": { "type": "default", "timezone": "Australia/Brisbane" },
				"position": { "type": "page_start" }
			}
			""";
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/pages"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>A page read from Notion carries its address.</summary>
	[Test]
	public async Task RetrievedPageHasItsUrl() {
		// Notion answers with a recorded page.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("PageObjectShouldHaveUrlPropertyResponse.json"));
		var client = new PagesClient(transport);
		var page = await client.RetrieveAsync(PageId);

		// The address was read, and the call was a signed GET of the page.
		var sent = transport.Request;
		Assert.That(page.Url, Is.EqualTo("https://www.notion.so/Avocado-251d2b5f268c4de2afe9c71ff92ca95c"));
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/pages/" + PageId));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A page is updated with a PATCH, and the updated property is then fetched as a property item.</summary>
	[Test]
	public async Task UpdateReadsThePageAndItsPropertyItem() {
		// Notion answers the update with the page and the fetch with the property item.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("UpdatePagePropertiesResponse.json")).Answer(InStockPropertyItemReply);
		var client = new PagesClient(transport);
		var update = new PagesUpdateParameters {
			Properties = new Dictionary<string, PropertyValue> { { "In stock", new CheckboxPropertyValue { Checkbox = true } } }
		};
		var page = await client.UpdateAsync(PageId, update);
		var inStock = new RetrievePropertyItemParameters { PageId = page.Id, PropertyId = page.Properties["In stock"].Id };
		var propertyItem = await client.RetrievePagePropertyItemAsync(inStock);

		// The page is not trashed, has both properties, and the box is checked.
		Assert.That(page.Id, Is.EqualTo(PageId));
		Assert.That(page.InTrash, Is.False);
		Assert.That(page.Properties, Has.Count.EqualTo(2));
		Assert.That(((CheckboxPropertyItem)propertyItem).Checkbox, Is.True);

		// A signed PATCH of the page was followed by a signed GET of the property item.
		var sent = transport.Requests;
		Assert.That(sent.Select(request => request.Method), Is.EqualTo(new[] { HttpMethod.Patch, HttpMethod.Get }));
		Assert.That(sent[0].Path, Is.EqualTo("/v1/pages/" + PageId));
		Assert.That(Uri.UnescapeDataString(sent[1].Path), Is.EqualTo($"/v1/pages/{PageId}/properties/{InStockPropertyId}"));
		Assert.That(sent.Select(request => request.Headers["Authorization"]), Is.All.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Select(request => request.Headers["Notion-Version"]), Is.All.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A page is trashed with a PATCH, and the reply is read as a trashed page.</summary>
	[Test]
	public async Task UpdateReadsATrashedPage() {
		// Notion answers the update with the trashed page and the fetch with the property item.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("TrashPageResponse.json")).Answer(InStockPropertyItemReply);
		var client = new PagesClient(transport);
		var update = new PagesUpdateParameters {
			InTrash = true,
			Properties = new Dictionary<string, PropertyValue> { { "In stock", new CheckboxPropertyValue { Checkbox = true } } }
		};
		var page = await client.UpdateAsync(PageId, update);
		var inStock = new RetrievePropertyItemParameters { PageId = page.Id, PropertyId = page.Properties["In stock"].Id };
		var propertyItem = await client.RetrievePagePropertyItemAsync(inStock);

		// The page is trashed, has its three properties, and the box is checked.
		Assert.That(page.Id, Is.EqualTo(PageId));
		Assert.That(page.InTrash, Is.True);
		Assert.That(page.Properties, Has.Count.EqualTo(3));
		Assert.That(((CheckboxPropertyItem)propertyItem).Checkbox, Is.True);

		// A signed PATCH of the page was followed by a signed GET of the property item.
		var sent = transport.Requests;
		Assert.That(sent.Select(request => request.Method), Is.EqualTo(new[] { HttpMethod.Patch, HttpMethod.Get }));
		Assert.That(sent[0].Path, Is.EqualTo("/v1/pages/" + PageId));
		Assert.That(Uri.UnescapeDataString(sent[1].Path), Is.EqualTo($"/v1/pages/{PageId}/properties/{InStockPropertyId}"));
		Assert.That(sent.Select(request => request.Headers["Authorization"]), Is.All.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Select(request => request.Headers["Notion-Version"]), Is.All.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Every member of a page update is written to the body under Notion's name for it.</summary>
	[Test]
	public async Task UpdatePatchesEveryMemberUnderNotionsName() {
		// Give every member a value.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("UpdatePagePropertiesResponse.json"));
		var client = new PagesClient(transport);
		var update = new PagesUpdateParameters {
			Icon = new EmojiPageIconRequest { Emoji = "\U0001F951" },
			Cover = new ExternalPageCoverRequest { External = new ExternalPageCoverRequest.Info { Url = "https://example.com/cover.png" } },
			InTrash = true,
			Properties = new Dictionary<string, PropertyValue>(),
			Template = new TemplateIdPageTemplate { TemplateId = "a5da15f6-b853-455d-8827-f906fb52db2b" },
			EraseContent = true,
			IsLocked = false
		};
		await client.UpdateAsync(PageId, update);

		// The call was a PATCH of the page whose body holds the seven members and nothing else.
		var sent = transport.Request;
		var expected = """
			{
				"icon": { "type": "emoji", "emoji": "🥑" },
				"cover": { "type": "external", "external": { "url": "https://example.com/cover.png" } },
				"in_trash": true,
				"properties": {},
				"template": { "type": "template_id", "template_id": "a5da15f6-b853-455d-8827-f906fb52db2b" },
				"erase_content": true,
				"is_locked": false
			}
			""";
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Patch));
		Assert.That(sent.Path, Is.EqualTo("/v1/pages/" + PageId));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>An update leaves out the members that were not given, so a page in the trash is not restored by a change to something else.</summary>
	[Test]
	public async Task UpdateLeavesOutWhatWasNotGiven() {
		// Lock the page and give nothing else.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("UpdatePagePropertiesResponse.json"));
		var client = new PagesClient(transport);
		await client.UpdateAsync(PageId, new PagesUpdateParameters { IsLocked = true });

		// The body holds the lock alone.
		var sent = transport.Request;
		Assert.That(JToken.DeepEquals(JToken.Parse("""{"is_locked":true}"""), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>A page of the values of a property is fetched with a GET whose query holds the cursor and the page size.</summary>
	[Test]
	public async Task RetrievePropertyItemSendsThePagingInTheQuery() {
		// Ask for five values of a property after a cursor.
		using var transport = new ScriptedNotionClient().Answer(InStockPropertyItemReply);
		var client = new PagesClient(transport);
		var parameters = new RetrievePropertyItemParameters { PageId = PageId, PropertyId = "title", StartCursor = "cursor123", PageSize = 5 };
		await client.RetrievePagePropertyItemAsync(parameters);

		// The call was a signed GET of the property with the two values in its query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo($"/v1/pages/{PageId}/properties/title"));
		Assert.That(sent.Query, Is.EqualTo("?start_cursor=cursor123&page_size=5"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>The Markdown of a page is fetched with a GET whose query says whether transcripts are included, and is read from the reply.</summary>
	[TestCase(false, null, "?include_transcript=false")]
	[TestCase(true, null, "?include_transcript=true")]
	[TestCase(false, "v2", "?include_transcript=false&markdown_version=v2")]
	public async Task RetrieveAsMarkdownSendsTheTranscriptChoiceInTheQuery(bool includeTranscript, string markdownVersion, string query) {
		// Notion answers with the Markdown of the page.
		using var transport = new ScriptedNotionClient().Answer(MarkdownReply);
		var client = new PagesClient(transport);
		var request = new RetrievePageAsMarkdownRequest { PageId = PageId, IncludeTranscript = includeTranscript, MarkdownVersion = markdownVersion };
		var markdown = await client.RetrieveAsMarkdownAsync(request);

		// The reply was read.
		Assert.That(markdown.Id, Is.EqualTo(PageId));
		Assert.That(markdown.Markdown, Is.EqualTo("# Avocado"));
		Assert.That(markdown.Truncated, Is.False);

		// The call was a signed GET of the page's Markdown with the choice in its query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo($"/v1/pages/{PageId}/markdown"));
		Assert.That(sent.Query, Is.EqualTo(query));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A page is moved with a POST whose body names the new parent under Notion's names, and the page is read from the reply.</summary>
	[Test]
	public async Task MovePostsTheNewParent() {
		// Move the page under another page.
		var parentId = "3c357473-a281-49a4-88c0-10d2b245a589";
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("PageObjectShouldHaveUrlPropertyResponse.json"));
		var client = new PagesClient(transport);
		var page = await client.MoveAsync(new MovePageRequest { PageId = PageId, Parent = MovePageParent.Page(parentId) });

		// The page was read.
		Assert.That(page.Id, Is.EqualTo(PageId));

		// The call was a signed POST to the page's move address. Its body holds the parent alone, and the ID of the moved page is in
		// the address only.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo($"/v1/pages/{PageId}/move"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
		Assert.That(JToken.DeepEquals(JToken.Parse($$"""{ "parent": { "type": "page_id", "page_id": "{{parentId}}" } }"""), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Each Markdown operation is sent with a PATCH whose body holds its details under the name of the operation.</summary>
	[TestCaseSource(nameof(MarkdownOperations))]
	public async Task UpdateMarkdownPatchesTheOperation(UpdatePageMarkdownBody operation, string expectedBody) {
		// Notion answers with the Markdown of the page after the change.
		using var transport = new ScriptedNotionClient().Answer(MarkdownReply);
		var client = new PagesClient(transport);
		var markdown = await client.UpdateMarkdownAsync(PageId, operation);

		// The reply was read.
		Assert.That(markdown.Id, Is.EqualTo(PageId));
		Assert.That(markdown.Markdown, Is.EqualTo("# Avocado"));

		// The call was a signed PATCH of the page's Markdown with the operation as its body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Patch));
		Assert.That(sent.Path, Is.EqualTo($"/v1/pages/{PageId}/markdown"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
		Assert.That(JToken.DeepEquals(JToken.Parse(expectedBody), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Creating a page without parameters is refused under the name of the parameter.</summary>
	[Test]
	public async Task CreateRefusesMissingParameters() {
		// Create without parameters.
		using var transport = new ScriptedNotionClient();
		var client = new PagesClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.CreateAsync(null),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("pagesCreateParameters")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Creating a page without a parent is refused.</summary>
	[Test]
	public async Task CreateRefusesAMissingParent() {
		// Build parameters without a parent.
		using var transport = new ScriptedNotionClient();
		var client = new PagesClient(transport);
		var parameters = PagesCreateParametersBuilder.Create(null).Build();

		// The parent is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.CreateAsync(parameters),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("Parent")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Creating a page without properties is refused.</summary>
	[Test]
	public async Task CreateRefusesMissingProperties() {
		// Parameters with a parent page and no properties.
		using var transport = new ScriptedNotionClient();
		var client = new PagesClient(transport);
		var parameters = new PagesCreateParameters { Parent = new PageParentRequest { PageId = "3c357473-a281-49a4-88c0-10d2b245a589" }, Properties = null };

		// The properties are named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.CreateAsync(parameters),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("Properties")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Each Markdown operation, with the body it is sent as.</summary>
	private static IEnumerable<TestCaseData> MarkdownOperations() {
		// Content is inserted after existing content, at the start of the page or at its end.
		yield return new TestCaseData(
			new InsertContentMarkdownBody { InsertContent = new InsertContentData { Content = "New text", After = "Intro...end" } },
			"""{"type":"insert_content","insert_content":{"content":"New text","after":"Intro...end"}}"""
		).SetArgDisplayNames("InsertContentAfter");
		yield return new TestCaseData(
			new InsertContentMarkdownBody { InsertContent = new InsertContentData { Content = "New text", Position = new StartMarkdownInsertPosition() } },
			"""{"type":"insert_content","insert_content":{"content":"New text","position":{"type":"start"}}}"""
		).SetArgDisplayNames("InsertContentAtStart");
		yield return new TestCaseData(
			new InsertContentMarkdownBody { InsertContent = new InsertContentData { Content = "New text", Position = new EndMarkdownInsertPosition() } },
			"""{"type":"insert_content","insert_content":{"content":"New text","position":{"type":"end"}}}"""
		).SetArgDisplayNames("InsertContentAtEnd");

		// A range, chosen pieces or all of the content is replaced.
		yield return new TestCaseData(
			new ReplaceContentRangeMarkdownBody {
				ReplaceContentRange = new ReplaceContentRangeData { Content = "New text", ContentRange = "Intro...end", AllowDeletingContent = true }
			},
			"""{"type":"replace_content_range","replace_content_range":{"content":"New text","content_range":"Intro...end","allow_deleting_content":true}}"""
		).SetArgDisplayNames("ReplaceContentRange");
		yield return new TestCaseData(
			new UpdateContentMarkdownBody {
				UpdateContent = new UpdateContentData {
					ContentUpdates = new List<ContentUpdate> { new ContentUpdate { OldStr = "old", NewStr = "new", ReplaceAllMatches = true } },
					AllowDeletingContent = false
				}
			},
			"""
			{
				"type": "update_content",
				"update_content": {
					"content_updates": [{ "old_str": "old", "new_str": "new", "replace_all_matches": true }],
					"allow_deleting_content": false
				}
			}
			"""
		).SetArgDisplayNames("UpdateContent");
		yield return new TestCaseData(
			new ReplaceContentMarkdownBody { ReplaceContent = new ReplaceContentData { NewStr = "# All new", AllowDeletingContent = true } },
			"""{"type":"replace_content","replace_content":{"new_str":"# All new","allow_deleting_content":true}}"""
		).SetArgDisplayNames("ReplaceContent");
	}

	/// <summary>Reads a recorded reply of the page endpoints from the output folder.</summary>
	/// <param name="fileName">The name of the file under <c>V1\Data\pages</c>.</param>
	private static Task<string> ReadDataAsync(string fileName)
		=> File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "V1", "Data", "pages", fileName));
}
