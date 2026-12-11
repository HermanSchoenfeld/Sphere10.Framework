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

/// <summary>The new content of a table row block.</summary>
public class TableRowUpdateBlock : UpdateBlock {

	/// <summary>The cells of the row.</summary>
	[JsonProperty("table_row")]
	public Info TableRow { get; set; }

	/// <summary>The content of a table row block.</summary>
	public class Info {

		/// <summary>The cells of the row from the first column on, each as the rich text it holds.</summary>
		[JsonProperty("cells")]
		public IEnumerable<IEnumerable<RichTextTextInput>> Cells { get; set; }
	}
}
