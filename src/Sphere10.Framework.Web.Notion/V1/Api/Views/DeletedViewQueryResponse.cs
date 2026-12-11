// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Notion's confirmation that a view query is deleted.</summary>
public class DeletedViewQueryResponse {

	/// <summary>The kind of object, as Notion names it.</summary>
	[JsonProperty("object")]
	public string Object { get; set; }

	/// <summary>The ID of the deleted query.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>Whether the query is deleted.</summary>
	[JsonProperty("deleted")]
	public bool Deleted { get; set; }
}
