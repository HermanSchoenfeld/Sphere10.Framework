// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>Asks Notion to sign the address of one file, naming the record that gives the caller the right to read it.</summary>
public class SignedUrlRequest {

	/// <summary>Creates an empty request for the serializer.</summary>
	public SignedUrlRequest() {
	}

	/// <summary>Creates a request for a file of a block.</summary>
	/// <param name="url">The stored address of the file.</param>
	/// <param name="blockId">The ID of the block that holds the file.</param>
	public SignedUrlRequest(string url, string blockId) {
		Url = url;
		PermissionRecord = new RecordPointer(RecordPointer.BlockTable, blockId);
	}

	/// <summary>The record that holds the file.</summary>
	[JsonProperty("permissionRecord")]
	public RecordPointer PermissionRecord { get; set; }

	/// <summary>The stored address of the file.</summary>
	[JsonProperty("url")]
	public string Url { get; set; }
}
