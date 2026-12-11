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
/// The new content of a block, sent as the body of a block update. Each block type that can be updated has a class of its own, which
/// writes the content under the name of that type.
/// </summary>
public interface IUpdateBlock {

	/// <summary>Whether the block is in the trash. True moves it there and false restores it. The value is sent with every update.</summary>
	[JsonProperty("in_trash")]
	bool InTrash { get; set; }
}
