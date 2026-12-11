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

/// <summary>The replacements that an <see cref="UpdateContentMarkdownBody"/> makes in the content of a page.</summary>
public class UpdateContentData {

	/// <summary>The replacements, each of which searches for text and replaces it.</summary>
	[JsonProperty("content_updates")]
	public IList<ContentUpdate> ContentUpdates { get; set; }

	/// <summary>True lets the operation delete child pages and databases. Null leaves Notion's default, which does not.</summary>
	[JsonProperty("allow_deleting_content")]
	public bool? AllowDeletingContent { get; set; }
}
