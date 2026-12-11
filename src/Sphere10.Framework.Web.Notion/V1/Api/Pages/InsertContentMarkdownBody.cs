// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Inserts Markdown into a page at a chosen place, or at its end.</summary>
public class InsertContentMarkdownBody : UpdatePageMarkdownBody {

	/// <summary>Notion's name for the operation, <c>insert_content</c>.</summary>
	public override string Type => "insert_content";

	/// <summary>The Markdown to insert and where it goes.</summary>
	[JsonProperty("insert_content")]
	public InsertContentData InsertContent { get; set; }
}
