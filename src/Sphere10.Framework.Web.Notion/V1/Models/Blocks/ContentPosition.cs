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
/// Controls where appended block children are placed within the parent block.
/// </summary>
public abstract class ContentPosition {
	[JsonProperty("type")]
	public abstract string Type { get; }
}

/// <summary>
/// Places the new blocks immediately after the specified existing block.
/// </summary>
public class AfterBlockContentPosition : ContentPosition {
	public override string Type => "after_block";

	[JsonProperty("after_block")]
	public AfterBlockReference AfterBlock { get; set; }
}

/// <summary>
/// Places the new blocks at the start of the parent block's children.
/// </summary>
public class StartContentPosition : ContentPosition {
	public override string Type => "start";
}

/// <summary>
/// Places the new blocks at the end of the parent block's children (default behaviour).
/// </summary>
public class EndContentPosition : ContentPosition {
	public override string Type => "end";
}
