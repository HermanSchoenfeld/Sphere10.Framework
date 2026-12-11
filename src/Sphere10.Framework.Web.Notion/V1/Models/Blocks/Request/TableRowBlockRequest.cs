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

public class TableRowBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("table_row")]
	public Info TableRow { get; set; }

	public override BlockType Type => BlockType.TableRow;

	public class Info {
		[JsonProperty("cells")]
		public IEnumerable<IEnumerable<RichTextText>> Cells { get; set; }
	}
}
