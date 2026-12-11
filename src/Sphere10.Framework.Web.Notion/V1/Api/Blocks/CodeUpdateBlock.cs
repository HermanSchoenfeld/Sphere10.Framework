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

/// <summary>The new content of a code block.</summary>
public class CodeUpdateBlock : UpdateBlock {

	/// <summary>The code, its language and its caption.</summary>
	[JsonProperty("code")]
	public Info Code { get; set; }

	/// <summary>The content of a code block.</summary>
	public class Info {

		/// <summary>The code as rich text.</summary>
		[JsonProperty("rich_text")]
		public IEnumerable<RichTextBase> RichText { get; set; }

		/// <summary>The programming language the code is shown in, by the name Notion gives it, such as <c>javascript</c>.</summary>
		[JsonProperty("language")]
		public string Language { get; set; }

		/// <summary>The caption shown under the code.</summary>
		[JsonProperty("caption")]
		public IEnumerable<RichTextBaseInput> Caption { get; set; }
	}
}
