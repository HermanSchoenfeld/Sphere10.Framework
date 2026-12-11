// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Names a data source and holds the changes to make to it. The request is sent as the body without the ID, and a member that is
/// null is left out and so stays as it is in Notion. The two trash flags are always sent.
/// </summary>
public class UpdateDataSourceRequest {

	/// <summary>The ID of the data source to change. It travels in the address, not in the body.</summary>
	[JsonIgnore]
	public string DataSourceId { get; set; }

	/// <summary>The new title as rich text, or null to keep the title.</summary>
	[JsonProperty("title")]
	public IEnumerable<RichTextBaseInput> Title { get; set; }

	/// <summary>The new icon, or null to keep the icon.</summary>
	[JsonProperty("icon")]
	public IPageIconRequest Icon { get; set; }

	/// <summary>The changes to the property schema, as the update of each property by its current name or ID, or null to keep the schema.</summary>
	[JsonProperty("properties")]
	public IDictionary<string, IUpdatePropertyConfigurationRequest> Properties { get; set; }

	/// <summary>Whether the data source is in the trash. True moves it there and false takes it out. The value is always sent.</summary>
	[JsonProperty("in_trash")]
	public bool InTrash { get; set; }

	/// <summary>The earlier name of <see cref="InTrash"/>, which Notion deprecated in API version 2026-03-11. The value is always sent.</summary>
	[Obsolete("Use InTrash instead. The 'archived' field is deprecated as of Notion API version 2026-03-11.")]
	[JsonProperty("archived")]
	public bool Archived { get; set; }

	/// <summary>The database to move the data source to, or null to leave it where it is.</summary>
	[JsonProperty("parent")]
	public IParentOfDataSourceRequest Parent { get; set; }
}
