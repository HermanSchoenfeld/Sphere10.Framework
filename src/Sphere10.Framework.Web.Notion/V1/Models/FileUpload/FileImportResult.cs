// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(FileImportSuccessResult), "success")]
[JsonSubType(typeof(FileImportErrorResult), "error")]
[JsonFallbackSubType(typeof(FileImportResult))]
public abstract class FileImportResult {
	[JsonProperty("type")]
	public virtual string Type { get; set; }

	[JsonProperty("imported_time")]
	[JsonConverter(typeof(IsoDateTimeConverter))]
	public DateTime ImportedTime { get; set; }
}
