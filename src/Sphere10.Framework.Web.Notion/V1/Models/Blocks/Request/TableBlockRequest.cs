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

public class TableBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("table")]
	public Info Table { get; set; }

	public override BlockType Type => BlockType.Table;

	public class Info {
		[JsonProperty("table_width")]
		public int TableWidth { get; set; }

		[JsonProperty("has_column_header")]
		public bool HasColumnHeader { get; set; }

		[JsonProperty("has_row_header")]
		public bool HasRowHeader { get; set; }

		[JsonProperty("children")]
		public IEnumerable<TableRowBlockRequest> Children { get; set; }
	}
}
