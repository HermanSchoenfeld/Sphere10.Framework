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

/// <summary>Names a comment and gives its new text. The request is sent as the body.</summary>
public class UpdateCommentRequest {

	/// <summary>
	/// The ID of the comment. It is part of the address and stays out of the body.
	/// </summary>
	[JsonIgnore]
	public string CommentId { get; set; }

	/// <summary>The new text of the comment, which replaces the old.</summary>
	[JsonProperty("rich_text")]
	public IEnumerable<RichTextBase> RichText { get; set; }
}
