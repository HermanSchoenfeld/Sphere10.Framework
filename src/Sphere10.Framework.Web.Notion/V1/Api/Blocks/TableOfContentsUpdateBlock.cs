// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// The update of a table of contents block. This update writes the table of contents without content, so it can only trash or
/// restore the block.
/// </summary>
public class TableOfContentsUpdateBlock : IUpdateBlock {

	/// <summary>Creates the update with the empty content the table of contents is written with.</summary>
	public TableOfContentsUpdateBlock()
		=> TableOfContents = new Info();

	/// <summary>The content of the table of contents, which is empty.</summary>
	[JsonProperty("table_of_contents")]
	public Info TableOfContents { get; set; }

	/// <inheritdoc />
	[JsonProperty("in_trash")]
	public bool InTrash { get; set; }

	/// <summary>The content this update writes for a table of contents block, which has no members.</summary>
	public class Info {
	}
}
