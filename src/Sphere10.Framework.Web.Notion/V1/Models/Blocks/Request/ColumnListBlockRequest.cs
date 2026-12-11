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

public class ColumnListBlockRequest : BlockObjectRequest, INonColumnBlockRequest {
	[JsonProperty("column_list")]
	public Info ColumnList { get; set; }

	public override BlockType Type => BlockType.ColumnList;

	public class Info {
		[JsonProperty("children")]
		public IEnumerable<ColumnBlockRequest> Children { get; set; }
	}
}
