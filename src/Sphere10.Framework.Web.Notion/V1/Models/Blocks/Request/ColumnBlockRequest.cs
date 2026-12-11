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

public class ColumnBlockRequest : BlockObjectRequest {
	public override BlockType Type => BlockType.Column;

	[JsonProperty("column")]
	public Info Column { get; set; }

	public class Info {
		[JsonProperty("children")]
		public IEnumerable<IColumnChildrenBlockRequest> Children { get; set; }

		/// <summary>
		/// Proportional width of this column relative to its siblings.
		/// </summary>
		[JsonProperty("width_ratio")]
		public double? WidthRatio { get; set; }
	}
}
