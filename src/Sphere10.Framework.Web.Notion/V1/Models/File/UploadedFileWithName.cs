// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UploadedFileWithName : FileObjectWithName {
	public override string Type => "file";

	[JsonProperty("file")]
	public Info File { get; set; }

	public class Info {
		[JsonProperty("url")]
		public string Url { get; set; }

		[JsonProperty("expiry_time")]
		public DateTime ExpiryTime { get; set; }
	}
}
