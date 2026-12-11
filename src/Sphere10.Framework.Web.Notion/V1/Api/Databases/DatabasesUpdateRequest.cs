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
/// Names a database and holds the changes to make to it. The request is sent as the body without the ID, and a member that is null
/// is left out and so stays as it is in Notion.
/// </summary>
public class DatabasesUpdateRequest {

	/// <summary>The ID of the database to change. It travels in the address, not in the body.</summary>
	[JsonIgnore]
	public string DatabaseId { get; set; }

	/// <summary>The new title as rich text, or null to keep the title.</summary>
	[JsonProperty("title")]
	public List<RichTextBaseInput> Title { get; set; }

	/// <summary>The new icon, or null to keep the icon.</summary>
	[JsonProperty("icon")]
	public IPageIconRequest Icon { get; set; }

	/// <summary>The new cover image, or null to keep the cover.</summary>
	[JsonProperty("cover")]
	public IPageCoverRequest Cover { get; set; }

	/// <summary>True to move the database to the trash, false to take it out, or null to leave it where it is.</summary>
	[JsonProperty("in_trash")]
	public bool? InTrash { get; set; }

	/// <summary>Whether the database is shown inline in its parent page instead of as a page of its own, or null to keep its display.</summary>
	[JsonProperty("is_inline")]
	public bool? IsInline { get; set; }

	/// <summary>The new description as rich text, or null to keep the description.</summary>
	[JsonProperty("description")]
	public List<RichTextBaseInput> Description { get; set; }

	/// <summary>True to lock the database against edits in Notion's interface, false to unlock it, or null to keep its lock.</summary>
	[JsonProperty("is_locked")]
	public bool? IsLocked { get; set; }

	/// <summary>The page or workspace to move the database to, or null to leave it where it is.</summary>
	[JsonProperty("parent")]
	public IParentOfDatabaseRequest Parent { get; set; }
}
