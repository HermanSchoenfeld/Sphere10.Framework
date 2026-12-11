// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V3;

namespace Sphere10.Framework.Web.Notion.Tests.V3;

/// <summary>
/// Reads public pages from Notion itself, without a session, to show that the client still matches the private API. The pages are the
/// public test pages of react-notion-x. The fixture runs only when asked for by name, since it needs the network and Notion limits
/// the rate of its private API.
/// </summary>
[TestFixture]
[Explicit("Calls Notion's private API over the network")]
[Category("LiveNotion")]
public class NotionClientLiveTests {

	/// <summary>A public page is read with its content, whichever form its ID is given in.</summary>
	[TestCase("067dd719a912471ea9a3ac10710e7fdf")]
	[TestCase("https://www.notion.so/saasifysh/Embeds-5d4e290ca4604d8fb809af806a6c1749")]
	[TestCase("2fea615a97a7401c81be486e4eec2e94")]
	[TestCase("e68c18a461904eb5a2ddc3748e76b893")]
	public async Task APublicPageIsReadWithItsContent(string page) {
		// Gather the page with the rows of its databases, failing on a database that cannot be queried.
		using var client = new NotionClient();
		var pageId = NotionId.Parse(page);
		var map = await client.GetPageAsync(page, new GetPageOptions { ThrowOnCollectionErrors = true });

		// The page is in the map with a version and an edit time, and so is every block of its content that Notion lets the public read.
		var block = map.GetBlock(pageId);
		Assert.That(block, Is.Not.Null);
		Assert.That(block.Id, Is.EqualTo(pageId));
		Assert.That(block.Version, Is.GreaterThan(0));
		Assert.That(block.LastEditedTime, Is.GreaterThan(0));
		Assert.That(map.GetTitle(block), Is.Not.Empty);
		var contentIds = map.GetPageContentBlockIds(pageId);
		Assert.That(contentIds.All(map.Blocks.ContainsKey), Is.True);
		TestContext.Out.WriteLine($"{map.GetTitle(block)}: " +
			$"{contentIds.Length} blocks, {map.Collections.Count} collections, {map.CollectionQueries.Count} queried, {map.SignedUrls.Count} signed addresses");

		// Each database on the page had each of its views queried.
		foreach (var database in contentIds.Select(map.GetBlock).Where(content => content is { IsCollectionView: true, ViewIds: not null }))
			Assert.That(map.CollectionQueries[map.GetCollectionId(database)].Keys, Is.SupersetOf(database.ViewIds));
	}

	/// <summary>The current state of several blocks comes back from one call, each with its version.</summary>
	[Test]
	public async Task TheStateOfSeveralBlocksComesFromOneCall() {
		using var client = new NotionClient();
		var ids = new[] { "067dd719-a912-471e-a9a3-ac10710e7fdf", "2fea615a-97a7-401c-81be-486e4eec2e94" };
		var records = await client.GetBlocksAsync(ids);
		foreach (var id in ids)
			Assert.That(records.RecordMap.GetBlock(id)?.Version, Is.GreaterThan(0), id);
	}

	/// <summary>A page that is private or does not exist is reported, not returned empty.</summary>
	[TestCase("bdecdf150d0e40cb9f3412be132335d4")]
	public async Task APrivatePageIsNotFound(string pageId) {
		using var client = new NotionClient();
		await Assert.ThatAsync(() => client.GetPageAsync(pageId), Throws.TypeOf<NotionApiException>());
	}
}
