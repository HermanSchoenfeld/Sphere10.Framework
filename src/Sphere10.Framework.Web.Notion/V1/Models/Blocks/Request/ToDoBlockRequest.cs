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

public class ToDoBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("to_do")]
	public Info ToDo { get; set; }

	public override BlockType Type => BlockType.ToDo;

	public class Info {
		[JsonProperty("rich_text")]
		public IEnumerable<RichTextBase> RichText { get; set; }

		[JsonProperty("checked")]
		public bool IsChecked { get; set; }

		[JsonProperty("color")]
		public Color? Color { get; set; }

		[JsonProperty("children")]
		public IEnumerable<INonColumnBlockRequest> Children { get; set; }
	}
}
