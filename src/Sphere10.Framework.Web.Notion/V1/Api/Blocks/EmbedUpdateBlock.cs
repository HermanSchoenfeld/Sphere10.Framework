// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The new content of an embed block.</summary>
public class EmbedUpdateBlock : UpdateBlock {

	/// <summary>The address of what the block embeds.</summary>
	[JsonProperty("embed")]
	public Info Embed { get; set; }

	/// <summary>The content of an embed block.</summary>
	public class Info {

		/// <summary>The address of the embedded website or media.</summary>
		[JsonProperty("url")]
		public string Url { get; set; }
	}
}
