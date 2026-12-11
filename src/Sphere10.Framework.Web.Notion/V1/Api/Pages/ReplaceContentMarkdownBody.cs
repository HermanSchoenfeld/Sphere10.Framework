// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Replaces all content of a page with new Markdown.</summary>
public class ReplaceContentMarkdownBody : UpdatePageMarkdownBody {

	/// <summary>Notion's name for the operation, <c>replace_content</c>.</summary>
	public override string Type => "replace_content";

	/// <summary>The new Markdown, and whether child pages and databases may be deleted with the old content.</summary>
	[JsonProperty("replace_content")]
	public ReplaceContentData ReplaceContent { get; set; }
}
