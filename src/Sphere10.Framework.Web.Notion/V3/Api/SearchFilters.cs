// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>What search results must match besides the text. The defaults are those of Notion's quick find on a public page.</summary>
public class SearchFilters {

	/// <summary>Whether to return only pages in the trash.</summary>
	[JsonProperty("isDeletedOnly")]
	public bool IsDeletedOnly { get; set; }

	/// <summary>Whether to return only pages a reader can navigate to.</summary>
	[JsonProperty("isNavigableOnly")]
	public bool IsNavigableOnly { get; set; }

	/// <summary>Whether to leave out the page templates of databases.</summary>
	[JsonProperty("excludeTemplates")]
	public bool ExcludeTemplates { get; set; } = true;

	/// <summary>Whether to return only pages the caller may edit.</summary>
	[JsonProperty("requireEditPermissions")]
	public bool RequireEditPermissions { get; set; }

	/// <summary>Whether to include pages that are public but not shared with the caller.</summary>
	[JsonProperty("includePublicPagesWithoutExplicitAccess")]
	public bool IncludePublicPagesWithoutExplicitAccess { get; set; } = true;

	/// <summary>The IDs of pages the results must lie below.</summary>
	[JsonProperty("ancestors")]
	public string[] Ancestors { get; set; } = [];

	/// <summary>The IDs of users, one of whom must have created a result.</summary>
	[JsonProperty("createdBy")]
	public string[] CreatedBy { get; set; } = [];

	/// <summary>The IDs of users, one of whom must have last edited a result.</summary>
	[JsonProperty("editedBy")]
	public string[] EditedBy { get; set; } = [];

	/// <summary>The period a result must have been last edited in, in the form Notion's quick find sends. Empty for any time.</summary>
	[JsonProperty("lastEditedTime")]
	public JObject LastEditedTime { get; set; } = new();

	/// <summary>The period a result must have been created in, in the form Notion's quick find sends. Empty for any time.</summary>
	[JsonProperty("createdTime")]
	public JObject CreatedTime { get; set; } = new();
}
