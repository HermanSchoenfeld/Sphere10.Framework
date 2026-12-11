// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The range of a page's content that a <see cref="ReplaceContentRangeMarkdownBody"/> replaces, and the Markdown that replaces it.</summary>
public class ReplaceContentRangeData {

	/// <summary>The enhanced Markdown that replaces the range.</summary>
	[JsonProperty("content")]
	public string Content { get; set; }

	/// <summary>
	/// The content to replace, selected by its start and its end with an ellipsis between them, as in <c>start text...end text</c>.
	/// </summary>
	[JsonProperty("content_range")]
	public string ContentRange { get; set; }

	/// <summary>True lets the operation delete child pages and databases. Null leaves Notion's default, which does not.</summary>
	[JsonProperty("allow_deleting_content")]
	public bool? AllowDeletingContent { get; set; }
}
