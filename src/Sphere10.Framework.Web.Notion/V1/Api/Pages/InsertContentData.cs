// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The Markdown that an <see cref="InsertContentMarkdownBody"/> inserts into a page, and where it goes.</summary>
public class InsertContentData {

	/// <summary>The enhanced Markdown to insert.</summary>
	[JsonProperty("content")]
	public string Content { get; set; }

	/// <summary>
	/// The existing content to insert after, selected by its start and its end with an ellipsis between them, as in
	/// <c>start text...end text</c>. Null appends at the end of the page. It cannot be combined with <see cref="Position"/>.
	/// </summary>
	[JsonProperty("after")]
	public string After { get; set; }

	/// <summary>
	/// An explicit place for the content, a <see cref="StartMarkdownInsertPosition"/> or an <see cref="EndMarkdownInsertPosition"/>,
	/// or null for none. It cannot be combined with <see cref="After"/>.
	/// </summary>
	[JsonProperty("position")]
	public MarkdownInsertPosition Position { get; set; }
}
