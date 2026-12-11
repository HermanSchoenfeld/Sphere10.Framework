// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// The schema of a database: its name, its columns and which of them a page shows. The official API calls this a data source. The
/// rows are blocks of type <see cref="BlockType.Page"/> whose parent is the collection.
/// </summary>
public class Collection {

	/// <summary>The ID of the collection, which the official API uses as the data source ID.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The number of changes made to the record.</summary>
	[JsonProperty("version")]
	public long Version { get; set; }

	/// <summary>The name of the database.</summary>
	[JsonProperty("name")]
	public Decoration[] Name { get; set; }

	/// <summary>The description of the database.</summary>
	[JsonProperty("description")]
	public Decoration[] Description { get; set; }

	/// <summary>The columns of the database by their ID, a short code or <c>title</c> for the title column.</summary>
	[JsonProperty("schema")]
	public Dictionary<string, CollectionPropertySchema> Schema { get; set; }

	/// <summary>The icon of the database: an emoji or the address of an image.</summary>
	[JsonProperty("icon")]
	public string Icon { get; set; }

	/// <summary>The address of the database's cover image.</summary>
	[JsonProperty("cover")]
	public string Cover { get; set; }

	/// <summary>The ID of the block that holds the collection.</summary>
	[JsonProperty("parent_id")]
	public string ParentId { get; set; }

	/// <summary>The table of the parent, normally <c>block</c>.</summary>
	[JsonProperty("parent_table")]
	public string ParentTable { get; set; }

	/// <summary>The workspace of the collection.</summary>
	[JsonProperty("space_id")]
	public string SpaceId { get; set; }

	/// <summary>False once the collection is in the trash. A record that does not say is read as alive.</summary>
	[JsonProperty("alive")]
	public bool Alive { get; set; } = true;

	/// <summary>The collection this one was duplicated from.</summary>
	[JsonProperty("copied_from")]
	public string CopiedFrom { get; set; }

	/// <summary>The IDs of the page templates of the database.</summary>
	[JsonProperty("template_pages")]
	public string[] TemplatePages { get; set; }

	/// <summary>How the pages of the database present their properties.</summary>
	[JsonProperty("format")]
	public CollectionFormat Format { get; set; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}
