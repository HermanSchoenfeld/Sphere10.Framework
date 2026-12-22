// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;

namespace Sphere10.Framework.Web.VisualRenderer;

// The composed pages: a page of sections, a listing of articles, a library and a gallery. Each is drawn inside the page's frame from templates
// of its themes, which it fills from its own members: articles, articles_category, articles_summary and the rest for a listing, library_* for a
// library and gallery_* for a gallery. A theme that draws these pages differently overrides those templates.
public partial class HtmlRenderer {

	// The most page links that a listing shows on each side of its own file.
	private const int PageLinkReach = 2;

	// The most levels of categories or library items that a composed page draws.
	private const int MaximumCompositionDepth = 128;

	protected override string Render(SectionedPage page)
		=> RenderComposedPage(page, () => Merge(page.Sections.Select((section, index) => Render((Node)section, index))));

	protected override string Render(ArticlesPage page)
		=> RenderComposedPage(page, () => Render((Node)ComposeArticles(page)));

	protected override string Render(LibraryPage page)
		=> RenderComposedPage(page, () => page.Article is null ? Render((Node)ComposeLibraryListing(page)) : RenderLibraryArticle(page));

	protected override string Render(GalleryPage page)
		=> RenderComposedPage(page, () => Render((Node)ComposeGallery(page)));

	protected override string Render(LibraryNavigation navigation) => Render((Node)ComposeLibraryNavigation(navigation));

	/// <summary>
	/// Renders a page whose content the renderer composes: inside its themes and tokens, with its framing parts, and inside the page's frame
	/// when it has one. Such a page never shows its title above its content.
	/// </summary>
	/// <param name="page">The page.</param>
	/// <param name="content">Draws the content inside the page's scope.</param>
	protected virtual string RenderComposedPage(PageBase page, Func<string> content) {
		var scope = EnterScope(page.Themes, null, page.Tokens);
		try {
			RenderFraming(page);
			var contents = content();
			return page.Frame ? RenderPageInternal(page, contents) : contents;
		} finally {
			LeaveScope(scope);
		}
	}

	// A template of the listing of articles: its categories beside the summaries of the articles of this file, and the links to its other files.
	private Template ComposeArticles(ArticlesPage page) {
		var counts = ListingCounts(page);
		return ComposeTemplate("articles", counts, [
			("category_root", page.Root is null ? new Group() : ComposeCategory(page.Root, 1, 0)),
			("categories", ComposeGroup(page.Categories.Select(category => ComposeCategory(category, 1, 0)))),
			("summaries", ComposeGroup(page.Articles.Select(ComposeSummary))),
			("pagination", ComposeTemplate("articles_pagination", counts, [("links", ComposeGroup(ComposePageLinks(page)))]))
		]);
	}

	// One category of a listing, with the categories beneath it.
	private Template ComposeCategory(Category category, int indent, int depth) {
		if (depth > MaximumCompositionDepth)
			throw new InvalidOperationException("A category hierarchy exceeds the maximum depth.");
		return ComposeTemplate(category.Current ? "articles_category_active" : "articles_category",
			[("indent_level", indent.ToString(CultureInfo.InvariantCulture)), ("slug", category.Slug), ("url", category.Url), ("title", category.Title)],
			[("children", ComposeGroup(category.Children.Select(child => ComposeCategory(child, indent + 1, depth + 1))))]);
	}

	// One article of a listing: its title, date, feature and summary, as one link to the article.
	private Template ComposeSummary(ArticleSummary summary) {
		Block thumbnail = string.IsNullOrEmpty(summary.Icon) ? new Group()
			: VisualFormatting.IsImageIcon(summary.Icon) ? ComposeTemplate("articles_summary_thumbnail_image", [("url", summary.Icon)])
			: ComposeTemplate("articles_summary_thumbnail_emoji", [("emoji", summary.Icon)]);
		var feature = ComposeTemplate("articles_summary_feature", [("url", CssUrl(summary.Image))], [("thumbnail", thumbnail)]) with {
			Themes = summary.Themes
		};
		var created = summary.Created == DateTimeOffset.MinValue ? null : (DateTimeOffset?)summary.Created;
		return ComposeTemplate(summary.Alternate ? "articles_summary_alt" : "articles_summary", [
			("title", summary.Title),
			("created_on", created?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? ""),
			("created_on_formatted", created?.ToString("D") ?? ""),
			("summary", summary.Summary),
			("slug", summary.Slug),
			("url", summary.Url)
		], [("feature", feature)]);
	}

	// The position of this file of a listing, which its range line and its page links show.
	private static (string Name, string Value)[] ListingCounts(ListingPage page) {
		var total = page.TotalCount > 0 ? page.TotalCount : page.Articles.Length;
		var size = page.PageSize > 0 ? page.PageSize : Math.Max(page.Articles.Length, 1);
		return [
			("range_start", (total == 0 ? 0 : (page.PageNumber - 1) * size + 1).ToString(CultureInfo.InvariantCulture)),
			("range_end", Math.Min(page.PageNumber * size, total).ToString(CultureInfo.InvariantCulture)),
			("total_count", total.ToString(CultureInfo.InvariantCulture)),
			("page_number", page.PageNumber.ToString(CultureInfo.InvariantCulture)),
			("page_count", page.PageCount.ToString(CultureInfo.InvariantCulture))
		];
	}

	// The links to the other files of a listing: previous, the first and the last, those near this file with a gap where some are left out,
	// and next.
	private IEnumerable<Block> ComposePageLinks(ListingPage page) {
		if (page.PageCount <= 1)
			yield break;
		if (page.PageNumber > 1)
			yield return PageLink(page.PageNumber - 1, "Previous");
		var first = Math.Max(1, page.PageNumber - PageLinkReach);
		var last = Math.Min(page.PageCount, page.PageNumber + PageLinkReach);
		var previous = 0;
		foreach (var number in Enumerable.Range(first, Math.Max(0, last - first + 1)).Prepend(1).Append(page.PageCount).Distinct()) {
			if (previous != 0 && number > previous + 1)
				yield return ComposeTemplate("articles_page_gap");
			yield return number == page.PageNumber
				? ComposeTemplate("articles_page_active", [("label", number.ToString(CultureInfo.InvariantCulture))])
				: PageLink(number, number.ToString(CultureInfo.InvariantCulture));
			previous = number;
		}
		if (page.PageNumber < page.PageCount)
			yield return PageLink(page.PageNumber + 1, "Next");

		Template PageLink(int number, string label)
			=> ComposeTemplate("articles_page_link", [("url", number <= page.PageUrls.Length ? page.PageUrls[number - 1] : ""), ("label", label)]);
	}

	// The listing of a library or of one of its topics: the library's navigation beside a header and the summaries of the pages beneath it.
	private Template ComposeLibraryListing(LibraryPage page) {
		Block header = page.IsLibraryRoot
			? ComposeTemplate("library_header_root", [("library_lead", page.Lead)])
			: ComposeTemplate("library_header", [("library_heading", page.Heading), ("library_lead", page.Lead)],
				[("breadcrumb", page.Breadcrumb is null ? new Group() : page.Breadcrumb)]);
		var counts = ListingCounts(page);
		var summaries = ComposeTemplate("articles_summaries", counts, [
			("summaries", ComposeGroup(page.Articles.Select(ComposeSummary))),
			("pagination", ComposeTemplate("articles_pagination", counts, [("links", ComposeGroup(ComposePageLinks(page)))]))
		]) with { Themes = page.ListingThemes };
		return ComposeTemplate("library_listing", LibraryTokens(page), [
			("navigation", page.Navigation is null ? new Group() : page.Navigation),
			("header", header),
			("summaries", summaries),
			("index", ComposeLibraryIndex(page))
		]);
	}

	// A page of a library inside the library's frame: the library's navigation around the page, which keeps its own themes.
	private string RenderLibraryArticle(LibraryPage page) {
		var frame = ComposeTemplate("library_article", LibraryTokens(page));
		return RenderTemplateNode(frame, [
			("navigation", () => page.Navigation is null ? string.Empty : Render((Node)page.Navigation)),
			("article", () => Render((Node)(page.Article with { Frame = false }))),
			("index", () => Render((Node)ComposeLibraryIndex(page)))
		]);
	}

	// What the frame of every library page says about its library and its own place in it.
	private static (string Name, string Value)[] LibraryTokens(LibraryPage page) => [
		("library_key", page.Library),
		("library_current", page.Current),
		("library_url", page.LibraryUrl),
		("library_title", page.LibraryTitle)
	];

	// The reference to the file that holds the library's whole navigation, when the page has one.
	private Block ComposeLibraryIndex(LibraryPage page)
		=> string.IsNullOrWhiteSpace(page.IndexUrl) ? new Group() : ComposeTemplate("library_index", [("url", page.IndexUrl)]);

	// The navigation of a library: its books, topics and entries, as far as the navigation lists them.
	private Template ComposeLibraryNavigation(LibraryNavigation navigation)
		=> ComposeTemplate("library_navigation",
			[("slug", navigation.Library), ("url", navigation.Url), ("title", navigation.Title), ("current", navigation.Current ? "page" : "false")],
			[("entries", ComposeGroup(navigation.Items.Select(item => ComposeLibraryItem(item, 0))))]);

	// One item of a library's navigation, with the items inside it.
	private Template ComposeLibraryItem(LibraryItem item, int depth) {
		if (depth > MaximumCompositionDepth)
			throw new InvalidOperationException("A library hierarchy exceeds the maximum depth.");
		(string Name, string Value)[] tokens = [("slug", item.Slug), ("url", item.Url), ("title", item.Title), ("current", item.Current ? "page" : "false")];
		return item switch {
			Book book => ComposeTemplate("library_book", [.. tokens, .. OpenTokens(book.Open, book.Current)],
				[("children", ComposeGroup(book.Items.Select(child => ComposeLibraryItem(child, depth + 1))))]),
			Topic topic => ComposeTemplate("library_topic",
				[.. tokens, ("count", topic.Count < 0 ? "" : topic.Count.ToString(CultureInfo.InvariantCulture)), .. OpenTokens(topic.Open, topic.Current)],
				[("children", ComposeGroup(topic.Items.Select(child => ComposeLibraryItem(child, depth + 1))))]),
			_ => ComposeTemplate("library_entry", tokens)
		};

		// The classes and the expanded state of an item that opens.
		static (string Name, string Value)[] OpenTokens(bool open, bool current) => [
			("state", (open ? " ln-library-open ln-library-on-path" : "") + (current ? " ln-library-current" : "")),
			("expanded", open ? "true" : "false")
		];
	}

	// The gallery: a badge for each category and a card for each page. The gallery's identifier, made from its title, names its elements.
	private Template ComposeGallery(GalleryPage page) {
		var galleryId = Tools.Text.ToCasing(TextCasing.KebabCase, page.Title, FirstCharacterPolicy.HtmlDomObj);
		return ComposeTemplate("gallery", [("gallery_id", galleryId)], [
			("badges", ComposeGroup(page.Badges.Select(badge => ComposeTemplate("gallery_badge",
				[("gallery_id", galleryId), ("badge_name", badge.Name), ("badge_title", badge.Title)])))),
			("cards", ComposeGroup(page.Cards.Select(card => ComposeTemplate("gallery_card", [
				("gallery_id", galleryId),
				("badges", string.Join(" ", card.Badges)),
				("url", card.Url),
				("title", card.Title),
				("summary", card.Summary)
			], [("cover", string.IsNullOrEmpty(card.Cover) ? new Group() : ComposeTemplate("gallery_card_cover", [("title", card.Title), ("url", card.Cover)]))]))))
		]);
	}

	/// <summary>
	/// Renders a template node with slots that are drawn by the caller, in their order and inside the template's scope, as
	/// <see cref="Render(Template)"/> draws a template's own slots. It lets a template hold what a slot cannot, such as a page.
	/// </summary>
	/// <param name="template">The template, which is drawn as a node of the content.</param>
	/// <param name="slots">The slots, each with what draws it.</param>
	protected string RenderTemplateNode(Template template, IReadOnlyList<(string Name, Func<string> Render)> slots) {
		RenderingContext.Enter(template, 0);
		try {
			return RenderTemplateSlots(template, slots);
		} finally {
			RenderingContext.Leave(template);
		}
	}

	// Draws a template that is the node being drawn: its tokens and themes are in force while its slots are drawn, in their order.
	private string RenderTemplateSlots(Template template, IEnumerable<(string Name, Func<string> Render)> slots) {
		var scope = EnterScope(template.Themes, null, template.Tokens);
		try {
			var tokens = new RenderTokens(template);
			foreach (var slot in slots)
				tokens[slot.Name] = slot.Render();
			return RenderTemplate(template.Name, tokens);
		} finally {
			LeaveScope(scope);
		}
	}

	// A template node whose tokens are text, encoded for HTML, and whose slots each hold one block.
	private static Template ComposeTemplate(string name, IEnumerable<(string Name, string Value)> tokens = null, IEnumerable<(string Name, Block Block)> slots = null)
		=> new() {
			Name = name,
			Tokens = (tokens ?? []).Select(token => new Token { Name = token.Name, Value = WebUtility.HtmlEncode(token.Value ?? "") }).ToArray(),
			Slots = (slots ?? []).Select(slot => new Slot { Name = slot.Name, Children = [slot.Block] }).ToArray()
		};

	// Several blocks as the one block that a slot takes.
	private static Group ComposeGroup(IEnumerable<Block> blocks) => new() { Children = blocks.ToArray() };
}
