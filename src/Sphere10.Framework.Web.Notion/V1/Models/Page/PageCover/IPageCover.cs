using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(ExternalPageCover), "external")]
[JsonSubType(typeof(FilePageCover), "file")]
[JsonFallbackSubType(typeof(ExternalPageCover))]
public interface IPageCover {
	[JsonProperty("type")]
	string Type { get; set; }
}
