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

public class TabBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	public override BlockType Type => BlockType.Tab;

	[JsonProperty("tab")]
	public Data Tab { get; set; }

	public class Data {
		/// <summary>
		/// Paragraph blocks that represent individual tabs. Only paragraph blocks are valid children.
		/// </summary>
		[JsonProperty("children")]
		public IEnumerable<ParagraphBlockRequest> Children { get; set; }
	}
}
