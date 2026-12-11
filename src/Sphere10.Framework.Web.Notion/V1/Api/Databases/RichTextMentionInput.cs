// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>A mention of a user, page, database or date in rich text sent to Notion.</summary>
public class RichTextMentionInput : RichTextBaseInput {

	/// <summary>The kind of rich text, always a mention.</summary>
	public override RichTextType Type => RichTextType.Mention;

	/// <summary>What is mentioned.</summary>
	[JsonProperty("mention")]
	public MentionInput Mention { get; set; }
}
