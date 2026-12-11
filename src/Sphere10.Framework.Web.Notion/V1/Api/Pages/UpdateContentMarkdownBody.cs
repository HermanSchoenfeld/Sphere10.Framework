// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Changes chosen pieces of the content of a page by searching for text and replacing it.</summary>
public class UpdateContentMarkdownBody : UpdatePageMarkdownBody {

	/// <summary>Notion's name for the operation, <c>update_content</c>.</summary>
	public override string Type => "update_content";

	/// <summary>The replacements to make.</summary>
	[JsonProperty("update_content")]
	public UpdateContentData UpdateContent { get; set; }
}
