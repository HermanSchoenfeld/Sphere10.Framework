// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>One replacement of an <see cref="UpdateContentMarkdownBody"/>, with the text to find in a page and the text that replaces it.</summary>
public class ContentUpdate {

	/// <summary>The existing content to find, which must match the content of the page exactly.</summary>
	[JsonProperty("old_str")]
	public string OldStr { get; set; }

	/// <summary>The content that replaces <see cref="OldStr"/>.</summary>
	[JsonProperty("new_str")]
	public string NewStr { get; set; }

	/// <summary>
	/// True replaces every match of <see cref="OldStr"/>. When false or null, which is Notion's default, the operation fails if there
	/// are several matches.
	/// </summary>
	[JsonProperty("replace_all_matches")]
	public bool? ReplaceAllMatches { get; set; }
}
