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
