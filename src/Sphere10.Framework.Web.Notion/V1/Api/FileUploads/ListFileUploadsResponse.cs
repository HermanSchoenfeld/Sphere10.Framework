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

/// <summary>A page of the integration's file uploads.</summary>
public class ListFileUploadsResponse : PaginatedList<FileUpload> {

	/// <summary>The member Notion adds to a list of file uploads, which holds nothing.</summary>
	[JsonProperty("file_uploads")]
	public Dictionary<string, object> FileUploads { get; set; }
}
