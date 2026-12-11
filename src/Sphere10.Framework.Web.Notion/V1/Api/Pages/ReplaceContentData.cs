// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The Markdown that a <see cref="ReplaceContentMarkdownBody"/> puts in place of all content of a page.</summary>
public class ReplaceContentData {

	/// <summary>The enhanced Markdown that becomes the whole content of the page.</summary>
	[JsonProperty("new_str")]
	public string NewStr { get; set; }

	/// <summary>True lets the operation delete child pages and databases. Null leaves Notion's default, which does not.</summary>
	[JsonProperty("allow_deleting_content")]
	public bool? AllowDeletingContent { get; set; }
}
