// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Builds the <see cref="PagesCreateParameters"/> of a new page step by step. Start with <see cref="Create"/>, add what the page
/// holds and finish with <see cref="Build"/>:
/// <code>
/// var parameters = PagesCreateParametersBuilder
/// 	.Create(new DatabaseParentRequest { DatabaseId = databaseId })
/// 	.AddProperty("Name", title)
/// 	.SetMarkdown("# Notes")
/// 	.Build();
/// </code>
/// </summary>
[SuppressMessage("ReSharper", "UnusedMember.Global")]
public class PagesCreateParametersBuilder {

	private readonly IList<IBlock> _children = new List<IBlock>();
	private readonly Dictionary<string, PropertyValue> _properties = new();
	private IPageCoverRequest _cover;
	private IPageIconRequest _icon;
	private IParentOfPageRequest _parent;
	private string _markdown;
	private PageTemplate _template;
	private PagePosition _position;

	/// <summary>Creates an empty builder. Callers start with <see cref="Create"/>, which names the parent.</summary>
	private PagesCreateParametersBuilder() {
	}

	/// <summary>Starts the parameters of a new page.</summary>
	/// <param name="parent">The database or page that the new page is created in.</param>
	/// <returns>A builder that holds the parent and nothing else.</returns>
	public static PagesCreateParametersBuilder Create(IParentOfPageRequest parent)
		=> new PagesCreateParametersBuilder { _parent = parent };

	/// <summary>Gives the new page a property value.</summary>
	/// <param name="nameOrId">The name or ID of the property.</param>
	/// <param name="value">The value of the property.</param>
	/// <returns>This builder.</returns>
	public PagesCreateParametersBuilder AddProperty(string nameOrId, PropertyValue value) {
		// A value given again for the same property replaces the earlier one.
		_properties[nameOrId] = value;
		return this;
	}

	/// <summary>Adds a block to the end of the new page's content.</summary>
	/// <param name="block">The block.</param>
	/// <returns>This builder.</returns>
	public PagesCreateParametersBuilder AddPageContent(IBlock block) {
		// The blocks keep the order they are added in.
		_children.Add(block);
		return this;
	}

	/// <summary>Gives the new page an icon.</summary>
	/// <param name="pageIcon">The icon, or null for none.</param>
	/// <returns>This builder.</returns>
	public PagesCreateParametersBuilder SetIcon(IPageIconRequest pageIcon) {
		// The latest icon is the one the page gets.
		_icon = pageIcon;
		return this;
	}

	/// <summary>Gives the new page a cover image.</summary>
	/// <param name="pageCover">The cover, or null for none.</param>
	/// <returns>This builder.</returns>
	public PagesCreateParametersBuilder SetCover(IPageCoverRequest pageCover) {
		// The latest cover is the one the page gets.
		_cover = pageCover;
		return this;
	}

	/// <summary>Gives the new page its content as Notion's enhanced Markdown.</summary>
	/// <param name="markdown">The Markdown, or null for none.</param>
	/// <returns>This builder.</returns>
	public PagesCreateParametersBuilder SetMarkdown(string markdown) {
		// The latest Markdown is the content the page gets.
		_markdown = markdown;
		return this;
	}

	/// <summary>Applies a template to the new page. A template cannot be combined with blocks or Markdown.</summary>
	/// <param name="template">The template, or null for none.</param>
	/// <returns>This builder.</returns>
	public PagesCreateParametersBuilder SetTemplate(PageTemplate template) {
		// The latest template is the one applied.
		_template = template;
		return this;
	}

	/// <summary>Places the new page within its parent.</summary>
	/// <param name="position">The place, or null for Notion's default place.</param>
	/// <returns>This builder.</returns>
	public PagesCreateParametersBuilder SetPosition(PagePosition position) {
		// The latest place is the one the page gets.
		_position = position;
		return this;
	}

	/// <summary>Makes the parameters from what the builder was given.</summary>
	/// <returns>The parameters of the new page. Their children are null when no block was added.</returns>
	public PagesCreateParameters Build()
		=> new PagesCreateParameters {
			Parent = _parent,
			Properties = _properties,
			Children = _children.Count > 0 ? _children : null,
			Icon = _icon,
			Cover = _cover,
			Markdown = _markdown,
			Template = _template,
			Position = _position
		};
}
