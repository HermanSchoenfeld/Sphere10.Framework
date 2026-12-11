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

public class SyncedBlockBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("synced_block")]
	public Data SyncedBlock { get; set; }

	public override BlockType Type => BlockType.SyncedBlock;

	public class Data {
		[JsonProperty("synced_from", NullValueHandling = NullValueHandling.Include)]
		public SyncedFromBlockId SyncedFrom { get; set; }

		[JsonProperty("children")]
		public IEnumerable<ISyncedBlockChildrenRequest> Children { get; set; }

		public class SyncedFromBlockId {
			[JsonProperty("type")]
			public string Type { get; set; }

			[JsonProperty("block_id")]
			public string BlockId { get; set; }
		}
	}
}
