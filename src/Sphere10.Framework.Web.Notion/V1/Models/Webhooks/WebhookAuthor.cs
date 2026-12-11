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
/// Represents a user or bot that performed a webhook-triggering action.
/// </summary>
public class WebhookAuthor {
	/// <summary>
	/// The ID of the user or bot.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>
	/// The type of the author. Either "person" or "bot".
	/// </summary>
	[JsonProperty("type")]
	public string Type { get; set; }
}
