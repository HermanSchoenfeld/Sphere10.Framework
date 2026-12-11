// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class Comment : IObject {
	[JsonProperty("parent")]
	public IParentOfComment Parent { get; set; }

	[JsonProperty("discussion_id")]
	public string DiscussionId { get; set; }

	[JsonProperty("rich_text")]
	public IEnumerable<RichTextBase> RichText { get; set; }

	[JsonProperty("created_by")]
	public PartialUser CreatedBy { get; set; }

	[JsonProperty("created_time")]
	public DateTime CreatedTime { get; set; }

	[JsonProperty("last_edited_time")]
	public DateTime LastEditedTime { get; set; }

	public string Id { get; set; }

	public ObjectType Object => ObjectType.Comment;
}
