// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The new content of a synced block.</summary>
public class SyncedBlockUpdateBlock : UpdateBlock {

	/// <summary>Which block the synced block takes its content from.</summary>
	[JsonProperty("synced_block")]
	public Info SyncedBlock { get; set; }

	/// <summary>The content of a synced block.</summary>
	public class Info {

		/// <summary>The original block whose content this block shows.</summary>
		[JsonProperty("synced_from")]
		public SyncedFromBlockId SyncedFrom { get; set; }

		/// <summary>Names the original block of a synced block.</summary>
		public class SyncedFromBlockId {

			/// <summary>The ID of the original block.</summary>
			[JsonProperty("block_id")]
			public string BlockId { get; set; }
		}
	}
}
