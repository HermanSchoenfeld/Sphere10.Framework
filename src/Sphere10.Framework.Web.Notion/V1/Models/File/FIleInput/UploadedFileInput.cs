// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UploadedFileInput : IFileObjectInput {
	[JsonProperty("file")]
	public Data File { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; }

	[JsonProperty("caption")]
	public IEnumerable<RichTextBaseInput> Caption { get; set; }

	public class Data {
		[JsonProperty("url")]
		public string Url { get; set; }

		[JsonProperty("expiry_time")]
		public DateTime ExpiryTime { get; set; }
	}
}
