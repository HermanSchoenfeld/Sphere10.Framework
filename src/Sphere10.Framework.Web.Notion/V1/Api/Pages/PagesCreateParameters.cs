// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Describes the page that <see cref="IPagesClient.CreateAsync"/> creates, with its parent, its property values and optionally its content,
/// icon, cover, template and position. <see cref="PagesCreateParametersBuilder"/> builds one step by step.
/// </summary>
public class PagesCreateParameters {

	/// <summary>The database or page that the new page is created in. A page cannot be created without it.</summary>
	[JsonProperty("parent")]
	public IParentOfPageRequest Parent { get; set; }

	/// <summary>
	/// The property values of the new page by the name or ID of each property. A page cannot be created without them. Under a
	/// database they must fit the database's schema, and under a page the only valid property is the title.
	/// </summary>
	[JsonProperty("properties")]
	public IDictionary<string, PropertyValue> Properties { get; set; }

	/// <summary>The content of the new page as blocks, or null for none.</summary>
	[JsonProperty("children")]
	public IList<IBlock> Children { get; set; }

	/// <summary>The icon of the new page, or null for none.</summary>
	[JsonProperty("icon")]
	public IPageIconRequest Icon { get; set; }

	/// <summary>The cover image of the new page, or null for none.</summary>
	[JsonProperty("cover")]
	public IPageCoverRequest Cover { get; set; }

	/// <summary>The content of the new page as Notion's enhanced Markdown, or null for none.</summary>
	[JsonProperty("markdown")]
	public string Markdown { get; set; }

	/// <summary>
	/// The template applied to the new page, a <see cref="NonePageTemplate"/>, <see cref="DefaultPageTemplate"/> or
	/// <see cref="TemplateIdPageTemplate"/>, or null for none. A template cannot be combined with <see cref="Children"/> or
	/// <see cref="Markdown"/>.
	/// </summary>
	[JsonProperty("template")]
	public PageTemplate Template { get; set; }

	/// <summary>
	/// Where the new page is placed within its parent, an <see cref="AfterBlockPagePosition"/>, <see cref="PageStartPosition"/> or
	/// <see cref="PageEndPosition"/>, or null for Notion's default place.
	/// </summary>
	[JsonProperty("position")]
	public PagePosition Position { get; set; }
}
