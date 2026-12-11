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

/// <summary>A page of the page templates of a data source.</summary>
public class ListDataSourceTemplatesResponse {

	/// <summary>The templates of this page.</summary>
	[JsonProperty("templates")]
	public IEnumerable<DataSourceTemplate> Templates { get; set; }

	/// <summary>Whether more templates follow this page.</summary>
	[JsonProperty("has_more")]
	public bool HasMore { get; set; }

	/// <summary>The cursor that fetches the next page, or null after the last page.</summary>
	[JsonProperty("next_cursor")]
	public string NextCursor { get; set; }
}
