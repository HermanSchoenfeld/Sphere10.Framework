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

/// <summary>
/// A new comment, sent as the body. It names either the page it starts a discussion on or the discussion it replies to, and the one
/// that is null is left out.
/// </summary>
public class CreateCommentRequest {

	/// <summary>The ID of the discussion the comment replies to, or null for a comment on a page.</summary>
	[JsonProperty("discussion_id")]
	public string DiscussionId { get; set; }

	/// <summary>The text of the comment.</summary>
	[JsonProperty("rich_text")]
	public IEnumerable<RichTextBaseInput> RichText { get; set; }

	/// <summary>The page the comment starts a discussion on, or null for a reply to a discussion.</summary>
	[JsonProperty("parent")]
	public ParentPageInput Parent { get; set; }

	/// <summary>Makes a comment that starts a discussion on a page.</summary>
	/// <param name="parent">The page.</param>
	/// <param name="richText">The text of the comment.</param>
	/// <returns>The request, which names no discussion.</returns>
	public static CreateCommentRequest CreatePageComment(ParentPageInput parent, IEnumerable<RichTextBaseInput> richText)
		=> new() { Parent = parent, RichText = richText };

	/// <summary>Makes a comment that replies to a discussion.</summary>
	/// <param name="discussionId">The ID of the discussion.</param>
	/// <param name="richText">The text of the comment.</param>
	/// <returns>The request, which names no page.</returns>
	public static CreateCommentRequest CreateDiscussionComment(string discussionId, IEnumerable<RichTextBaseInput> richText)
		=> new() { DiscussionId = discussionId, RichText = richText };
}
