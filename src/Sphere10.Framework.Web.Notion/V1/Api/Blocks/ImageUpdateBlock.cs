// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The new content of an image block.</summary>
public class ImageUpdateBlock : UpdateBlock {

	/// <summary>The image file of the block, with its name and caption.</summary>
	[JsonProperty("image")]
	public IFileObjectInput Image { get; set; }
}
