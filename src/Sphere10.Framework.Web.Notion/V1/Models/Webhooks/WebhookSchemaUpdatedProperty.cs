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
/// Represents a database property that was created, updated, or deleted in a schema update event.
/// </summary>
public class WebhookSchemaUpdatedProperty {
	/// <summary>
	/// The ID of the database property that changed.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>
	/// The name of the database property, or <c>null</c> if deleted.
	/// </summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>
	/// The action taken on the property. One of "created", "updated", or "deleted".
	/// </summary>
	[JsonProperty("action")]
	public string Action { get; set; }
}
