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
/// Controls where a newly created page is positioned within its parent.
/// </summary>
public abstract class PagePosition {
	[JsonProperty("type")]
	public abstract string Type { get; }
}

/// <summary>
/// Places the new page immediately after the specified block.
/// </summary>
public class AfterBlockPagePosition : PagePosition {
	public override string Type => "after_block";

	[JsonProperty("after_block")]
	public AfterBlockReference AfterBlock { get; set; }
}

/// <summary>
/// The block after which the new page should be placed.
/// </summary>
public class AfterBlockReference {
	/// <summary>
	/// The ID of the block.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }
}

/// <summary>
/// Places the new page at the start of the parent.
/// </summary>
public class PageStartPosition : PagePosition {
	public override string Type => "page_start";
}

/// <summary>
/// Places the new page at the end of the parent.
/// </summary>
public class PageEndPosition : PagePosition {
	public override string Type => "page_end";
}
