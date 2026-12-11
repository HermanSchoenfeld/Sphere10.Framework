// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>Names one record of a workspace by the table that holds it and its ID, as the private API addresses records.</summary>
public class RecordPointer {

	/// <summary>The table of blocks, which holds pages too.</summary>
	public const string BlockTable = "block";

	/// <summary>The table of collections, the schemas of databases.</summary>
	public const string CollectionTable = "collection";

	/// <summary>The table of the views of collections.</summary>
	public const string CollectionViewTable = "collection_view";

	/// <summary>The table of users.</summary>
	public const string UserTable = "notion_user";

	/// <summary>The table of workspaces.</summary>
	public const string SpaceTable = "space";

	/// <summary>Creates an empty pointer for the serializer.</summary>
	public RecordPointer() {
	}

	/// <summary>Creates a pointer to a record.</summary>
	/// <param name="table">The table that holds the record, such as <see cref="BlockTable"/>.</param>
	/// <param name="id">The ID of the record.</param>
	/// <param name="spaceId">The workspace of the record, when known.</param>
	public RecordPointer(string table, string id, string spaceId = null) {
		Table = table;
		Id = id;
		SpaceId = spaceId;
	}

	/// <summary>The ID of the record.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The table that holds the record.</summary>
	[JsonProperty("table")]
	public string Table { get; set; }

	/// <summary>The workspace of the record, when Notion states it.</summary>
	[JsonProperty("spaceId", NullValueHandling = NullValueHandling.Ignore)]
	public string SpaceId { get; set; }
}
