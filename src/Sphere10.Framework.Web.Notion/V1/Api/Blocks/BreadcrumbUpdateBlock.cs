// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The update of a breadcrumb block. A breadcrumb has no content, so the update can only trash or restore the block.</summary>
public class BreadcrumbUpdateBlock : IUpdateBlock {

	/// <summary>Creates the update with the empty content a breadcrumb is written with.</summary>
	public BreadcrumbUpdateBlock()
		=> Breadcrumb = new Info();

	/// <summary>The content of the breadcrumb, which is empty.</summary>
	[JsonProperty("breadcrumb")]
	public Info Breadcrumb { get; set; }

	/// <inheritdoc />
	[JsonProperty("in_trash")]
	public bool InTrash { get; set; }

	/// <summary>The content of a breadcrumb block, which has no members.</summary>
	public class Info {
	}
}
