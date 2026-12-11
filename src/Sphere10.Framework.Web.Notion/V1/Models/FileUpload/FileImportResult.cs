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
