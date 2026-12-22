// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// The pages that the renderer composes from its templates: a listing of articles, a library's listings and one of its pages, and a gallery.
/// Between them they ask for every template that those pages are drawn from.
/// </summary>
internal static class ComposedPageTestData {

	/// <summary>Creates every composed page.</summary>
	public static PageBase[] CreatePages() => [CreateArticles(), CreateLibraryListing(), CreateLibraryRoot(), CreateLibraryArticle(), CreateGallery()];

	/// <summary>The second of seven files of a listing, with an active category, both kinds of thumbnail and a gap in its page links.</summary>
	public static ArticlesPage CreateArticles() => new() {
		Title = "Articles",
		Root = new Category { Title = "ALL", Url = "/articles", Slug = "articles", Current = true },
		Categories = [
			new Category { Title = "Blockchain", Url = "/articles/blockchain", Slug = "articles/blockchain", Children = [
				new Category { Title = "Security", Url = "/articles/blockchain/security", Slug = "articles/blockchain/security" }
			] }
		],
		Articles = [
			new ArticleSummary {
				Title = "First", Url = "/a/first", Slug = "a/first", Created = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), Icon = "🚀",
				Image = "https://example.test/first.png", Summary = "The first article."
			},
			new ArticleSummary { Title = "Second", Url = "/a/second", Slug = "a/second", Icon = "https://example.test/icon.png", Alternate = true, Themes = ["default"], Summary = "The second." }
		],
		PageNumber = 2,
		PageCount = 7,
		PageSize = 2,
		TotalCount = 13,
		PageUrls = Enumerable.Range(1, 7).Select(number => number == 1 ? "/articles" : "/articles?page=" + number).ToArray()
	};

	/// <summary>The listing of a topic of a library, with its way from the library and the library's index.</summary>
	public static LibraryPage CreateLibraryListing() => new() {
		Title = "Topic",
		Library = "guide",
		LibraryTitle = "Guide",
		LibraryUrl = "/guide",
		Current = "guide/topic",
		Heading = "Topic",
		Lead = "1 article",
		IndexUrl = "/guide.library.js",
		ListingThemes = ["default"],
		Breadcrumb = new Breadcrumb { Items = [new BreadcrumbItem { Label = "Guide", Url = "/guide" }, new BreadcrumbItem { Label = "Topic", Url = "/guide/topic", Current = true }] },
		Navigation = CreateLibraryNavigation(),
		Articles = [new ArticleSummary { Title = "Start", Url = "/guide/start", Slug = "guide/start", Summary = "Where to start." }],
		TotalCount = 1
	};

	/// <summary>The listing of a library itself, which has the root header.</summary>
	public static LibraryPage CreateLibraryRoot() => new() {
		Title = "Guide",
		Library = "guide",
		LibraryTitle = "Guide",
		LibraryUrl = "/guide",
		Current = "guide",
		Lead = "3 articles in 1 topic",
		Navigation = CreateLibraryNavigation() with { Current = true }
	};

	/// <summary>A page of a library inside the library's frame.</summary>
	public static LibraryPage CreateLibraryArticle() => new() {
		Title = "Start",
		Library = "guide",
		LibraryTitle = "Guide",
		LibraryUrl = "/guide",
		Current = "guide/start",
		Navigation = CreateLibraryNavigation(),
		Article = new Page { Title = "Start", Frame = false, Children = [new Paragraph { Content = ["Where to start."] }] }
	};

	/// <summary>A gallery with two badges, a card with a cover and one without.</summary>
	public static GalleryPage CreateGallery() => new() {
		Title = "Work",
		Badges = [new GalleryBadge { Name = "work-web", Title = "Web" }, new GalleryBadge { Name = "work-print", Title = "Print" }],
		Cards = [
			new Card { Title = "Site", Url = "/work/site", Cover = "https://example.test/site.png", CoverPosition = 0.25, Badges = ["work-web"], Summary = "A site." },
			new Card { Title = "Poster", Url = "/work/poster", Badges = ["work-print", "work-web"], Summary = "A poster." }
		]
	};

	/// <summary>The navigation of a small library: an entry, a book that holds an entry and a topic that holds one.</summary>
	public static LibraryNavigation CreateLibraryNavigation() => new() {
		Library = "guide",
		Title = "Guide",
		Url = "/guide",
		Items = [
			new Entry { Title = "Start", Url = "/guide/start", Slug = "guide/start", Current = true },
			new Book { Title = "Book", Url = "/guide/book", Slug = "guide/book", Open = true, Items = [new Entry { Title = "Chapter", Url = "/guide/book/chapter", Slug = "guide/book/chapter" }] },
			new Topic { Title = "Topic", Url = "/guide/topic", Slug = "guide/topic", Count = 1, Items = [new Entry { Title = "Inside", Url = "/guide/topic/inside", Slug = "guide/topic/inside" }] }
		]
	};
}
