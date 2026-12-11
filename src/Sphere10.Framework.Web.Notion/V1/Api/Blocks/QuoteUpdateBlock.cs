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

/// <summary>The new content of a quote block.</summary>
public class QuoteUpdateBlock : UpdateBlock {

	/// <summary>The text of the quote.</summary>
	[JsonProperty("quote")]
	public Info Quote { get; set; }

	/// <summary>The content of a quote block.</summary>
	public class Info {

		/// <summary>The rich text of the quote.</summary>
		[JsonProperty("rich_text")]
		public IEnumerable<RichTextBaseInput> RichText { get; set; }
	}
}
