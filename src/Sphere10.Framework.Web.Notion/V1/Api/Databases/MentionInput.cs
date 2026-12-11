// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>What a mention in rich text sent to Notion refers to. The type names the one member that is filled.</summary>
public class MentionInput {

	/// <summary>The kind of thing mentioned, which is the JSON name of the member that holds it, such as <c>user</c> or <c>page</c>.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }

	/// <summary>The person mentioned, when the mention is of a user.</summary>
	[JsonProperty("user")]
	public Person User { get; set; }

	/// <summary>The page mentioned, when the mention is of a page.</summary>
	[JsonProperty("page")]
	public ObjectId Page { get; set; }

	/// <summary>The database mentioned, when the mention is of a database.</summary>
	[JsonProperty("database")]
	public ObjectId Database { get; set; }

	/// <summary>The date mentioned, when the mention is of a date.</summary>
	[JsonProperty("date")]
	public Date Date { get; set; }
}
