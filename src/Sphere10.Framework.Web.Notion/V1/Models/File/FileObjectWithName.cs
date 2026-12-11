// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(UploadedFileWithName), "file")]
[JsonSubType(typeof(UploadedFileWithId), "file_upload")]
[JsonSubType(typeof(ExternalFileWithName), "external")]
[JsonFallbackSubType(typeof(FileObjectWithName))]
public abstract class FileObjectWithName {
	[JsonProperty("type")]
	public virtual string Type { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; }
}
