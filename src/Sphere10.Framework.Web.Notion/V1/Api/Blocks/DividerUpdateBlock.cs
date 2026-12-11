// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The update of a divider block. A divider has no content, so the update can only trash or restore the block.</summary>
public class DividerUpdateBlock : IUpdateBlock {

	/// <summary>Creates the update with the empty content a divider is written with.</summary>
	public DividerUpdateBlock()
		=> Divider = new Info();

	/// <summary>The content of the divider, which is empty.</summary>
	[JsonProperty("divider")]
	public Info Divider { get; set; }

	/// <inheritdoc />
	[JsonProperty("in_trash")]
	public bool InTrash { get; set; }

	/// <summary>The content of a divider block, which has no members.</summary>
	public class Info {
	}
}
