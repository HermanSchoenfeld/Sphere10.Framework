// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The new settings of a table block. The rows of a table are blocks of their own.</summary>
public class TableUpdateBlock : UpdateBlock {

	/// <summary>Which headers the table shows.</summary>
	[JsonProperty("table")]
	public Info Table { get; set; }

	/// <summary>The settings of a table block.</summary>
	public class Info {

		/// <summary>Whether the first row is shown as a header.</summary>
		[JsonProperty("has_column_header")]
		public bool HasColumnHeader { get; set; }

		/// <summary>Whether the first column is shown as a header.</summary>
		[JsonProperty("has_row_header")]
		public bool HasRowHeader { get; set; }
	}
}
