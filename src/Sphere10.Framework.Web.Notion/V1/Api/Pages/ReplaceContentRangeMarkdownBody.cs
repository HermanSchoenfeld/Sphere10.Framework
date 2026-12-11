// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Replaces a range of the content of a page with new Markdown.</summary>
public class ReplaceContentRangeMarkdownBody : UpdatePageMarkdownBody {

	/// <summary>Notion's name for the operation, <c>replace_content_range</c>.</summary>
	public override string Type => "replace_content_range";

	/// <summary>The range to replace and the Markdown that replaces it.</summary>
	[JsonProperty("replace_content_range")]
	public ReplaceContentRangeData ReplaceContentRange { get; set; }
}
