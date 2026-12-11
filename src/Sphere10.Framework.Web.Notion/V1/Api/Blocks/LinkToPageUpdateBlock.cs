// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The new content of a link-to-page block.</summary>
public class LinkToPageUpdateBlock : UpdateBlock {

	/// <summary>The page, database or comment the block links to.</summary>
	[JsonProperty("link_to_page")]
	public ILinkToPage LinkToPage { get; set; }
}
