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

/// <summary>Describes a database to create. The whole request is sent as the body, and a member that is null is left out.</summary>
public class DatabasesCreateRequest {

	/// <summary>The page the database is created under, or the workspace.</summary>
	[JsonProperty("parent")]
	public IParentOfDatabaseRequest Parent { get; set; }

	/// <summary>The title of the database as rich text, or null for none.</summary>
	[JsonProperty("title")]
	public List<RichTextBaseInput> Title { get; set; }

	/// <summary>The description of the database as rich text, or null for none.</summary>
	[JsonProperty("description")]
	public List<RichTextBaseInput> Description { get; set; }

	/// <summary>Whether the database is shown inline in its parent page instead of as a page of its own, or null for Notion's default.</summary>
	[JsonProperty("is_inline")]
	public bool? IsInline { get; set; }

	/// <summary>The first data source of the database, which gives it its property schema, or null for Notion's default.</summary>
	[JsonProperty("initial_data_source")]
	public InitialDataSourceRequest InitialDataSource { get; set; }

	/// <summary>The icon of the database, or null for none.</summary>
	[JsonProperty("icon")]
	public IPageIconRequest Icon { get; set; }

	/// <summary>The cover image of the database, or null for none.</summary>
	[JsonProperty("cover")]
	public IPageCoverRequest Cover { get; set; }
}
