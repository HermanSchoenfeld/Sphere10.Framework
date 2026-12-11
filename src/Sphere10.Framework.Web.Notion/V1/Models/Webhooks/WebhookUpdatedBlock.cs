// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Represents a block that was updated in a webhook event.
/// </summary>
public class WebhookUpdatedBlock {
	/// <summary>
	/// The ID of the updated block.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>
	/// The type of the updated block. One of "page", "database", or "block".
	/// </summary>
	[JsonProperty("type")]
	public string Type { get; set; }
}
