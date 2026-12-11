// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names a page as the parent of what a request creates.</summary>
public class ParentPageInput {

	/// <summary>The ID of the page.</summary>
	[JsonProperty("page_id")]
	public string PageId { get; set; }
}
