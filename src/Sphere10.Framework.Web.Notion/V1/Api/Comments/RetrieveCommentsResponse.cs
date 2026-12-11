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

/// <summary>A page of the comments of a page or block.</summary>
public class RetrieveCommentsResponse : PaginatedList<Comment> {

	/// <summary>The member Notion adds to a list of comments, which holds nothing.</summary>
	[JsonProperty("comment")]
	public Dictionary<string, object> Comment { get; set; }
}
