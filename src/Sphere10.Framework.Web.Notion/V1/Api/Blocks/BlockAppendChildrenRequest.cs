// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names a parent block and the new blocks to create as its children. The children and their position are sent as the body.</summary>
public class BlockAppendChildrenRequest {

	/// <summary>The blocks to create under the parent.</summary>
	[JsonProperty("children")]
	public IEnumerable<IBlockObjectRequest> Children { get; set; }

	/// <summary>
	/// Where the new blocks are placed among the parent's children, as an <see cref="AfterBlockContentPosition"/>, a
	/// <see cref="StartContentPosition"/> or an <see cref="EndContentPosition"/>. Null leaves the position out, and Notion places the
	/// blocks at the end.
	/// </summary>
	[JsonProperty("position")]
	public ContentPosition Position { get; set; }

	/// <summary>The ID of the parent block, which goes into the address and stays out of the body.</summary>
	[JsonIgnore]
	public string BlockId { get; set; }
}
