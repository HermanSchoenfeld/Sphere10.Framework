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
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="PagesClient"/> sends each call to its page endpoint with the integration's token and the API version, reads Notion's
/// recorded replies as pages and property items, and refuses to create a page without its parameters, parent or properties. The
/// cases follow the page tests of the Notion SDK for .NET.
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

	/// <summary>A page is fetched with a GET and read with its address, parent and trash state.</summary>
	[Test]
	public async Task RetrieveReadsThePage() {
		// Notion answers with a recorded page of a database.
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("PageObjectShouldHaveUrlPropertyResponse.json"));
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
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.PagesApiUrls.Retrieve(PageId)));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A page is created with a POST, and the new page is read from the reply.</summary>
	[Test]
	public async Task CreateReadsTheNewPage() {
		// Create a titled page in a database.
		var databaseId = "3c357473-a281-49a4-88c0-10d2b245a589";
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("CreatePageResponse.json"));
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
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.PagesApiUrls.Create()));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>The obsolete properties update sends a PATCH, and the updated property is then fetched as a property item.</summary>
	[Test]
	public async Task UpdatePropertiesReadsThePageAndItsPropertyItem() {
		// Notion answers the update with the page and the fetch with the property item.
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("UpdatePagePropertiesResponse.json")).Answer(InStockPropertyItemReply);
		var client = new PagesClient(transport);
		var updatedProperties = new Dictionary<string, PropertyValue> { { "In stock", new CheckboxPropertyValue { Checkbox = true } } };

		// The method stays tested until it is removed.
#pragma warning disable CS0618
		var page = await client.UpdatePropertiesAsync(PageId, updatedProperties);
#pragma warning restore CS0618
		var inStock = new RetrievePropertyItemParameters { PageId = page.Id, PropertyId = page.Properties["In stock"].Id };
		var propertyItem = await client.RetrievePagePropertyItemAsync(inStock);

		// The page has both properties and the box is checked.
		Assert.That(page.Id, Is.EqualTo(PageId));
		Assert.That(page.Properties, Has.Count.EqualTo(2));
		Assert.That(((CheckboxPropertyItem)propertyItem).Checkbox, Is.True);

		// A signed PATCH of the page was followed by a signed GET of the property item.
		var sent = transport.Requests;
		Assert.That(sent.Select(request => request.Method), Is.EqualTo(new[] { HttpMethod.Patch, HttpMethod.Get }));
		Assert.That(sent[0].Path, Is.EqualTo(ApiEndpoints.PagesApiUrls.UpdateProperties(PageId)));
		Assert.That(Uri.UnescapeDataString(sent[1].Path), Is.EqualTo(ApiEndpoints.PagesApiUrls.RetrievePropertyItem(PageId, InStockPropertyId)));
		Assert.That(sent.Select(request => request.Headers["Authorization"]), Is.All.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Select(request => request.Headers["Notion-Version"]), Is.All.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A page read from Notion carries its address.</summary>
	[Test]
	public async Task RetrievedPageHasItsUrl() {
		// Notion answers with a recorded page.
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("PageObjectShouldHaveUrlPropertyResponse.json"));
		var client = new PagesClient(transport);
		var page = await client.RetrieveAsync(PageId);

		// The address was read, and the call was a signed GET of the page.
		var sent = transport.Request;
		Assert.That(page.Url, Is.EqualTo("https://www.notion.so/Avocado-251d2b5f268c4de2afe9c71ff92ca95c"));
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.PagesApiUrls.Retrieve(PageId)));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A page is updated with a PATCH, and the updated property is then fetched as a property item.</summary>
	[Test]
	public async Task UpdateReadsThePageAndItsPropertyItem() {
		// Notion answers the update with the page and the fetch with the property item.
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("UpdatePagePropertiesResponse.json")).Answer(InStockPropertyItemReply);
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
		Assert.That(sent[0].Path, Is.EqualTo(ApiEndpoints.PagesApiUrls.UpdateProperties(PageId)));
		Assert.That(Uri.UnescapeDataString(sent[1].Path), Is.EqualTo(ApiEndpoints.PagesApiUrls.RetrievePropertyItem(PageId, InStockPropertyId)));
		Assert.That(sent.Select(request => request.Headers["Authorization"]), Is.All.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Select(request => request.Headers["Notion-Version"]), Is.All.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A page is trashed with a PATCH, and the reply is read as a trashed page.</summary>
	[Test]
	public async Task UpdateReadsATrashedPage() {
		// Notion answers the update with the trashed page and the fetch with the property item.
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("TrashPageResponse.json")).Answer(InStockPropertyItemReply);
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
		Assert.That(sent[0].Path, Is.EqualTo(ApiEndpoints.PagesApiUrls.UpdateProperties(PageId)));
		Assert.That(Uri.UnescapeDataString(sent[1].Path), Is.EqualTo(ApiEndpoints.PagesApiUrls.RetrievePropertyItem(PageId, InStockPropertyId)));
		Assert.That(sent.Select(request => request.Headers["Authorization"]), Is.All.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Select(request => request.Headers["Notion-Version"]), Is.All.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Creating a page without parameters is refused under the name of the parameter.</summary>
	[Test]
	public async Task CreateRefusesMissingParameters() {
		// Create without parameters.
		using var transport = new ScriptedNotionRestClient();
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
		using var transport = new ScriptedNotionRestClient();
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
		using var transport = new ScriptedNotionRestClient();
		var client = new PagesClient(transport);
		var parameters = new PagesCreateParameters { Parent = new PageParentRequest { PageId = "3c357473-a281-49a4-88c0-10d2b245a589" }, Properties = null };

		// The properties are named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.CreateAsync(parameters),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("Properties")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Reads a recorded reply of the page endpoints from the output folder.</summary>
	/// <param name="fileName">The name of the file under <c>V1\Data\pages</c>.</param>
	private static Task<string> ReadDataAsync(string fileName)
		=> File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "V1", "Data", "pages", fileName));
}
