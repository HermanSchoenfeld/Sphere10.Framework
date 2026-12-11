// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The base of most block updates, which holds the trash flag they all send.</summary>
public abstract class UpdateBlock : IUpdateBlock {

	/// <inheritdoc />
	[JsonProperty("in_trash")]
	public bool InTrash { get; set; }
}
