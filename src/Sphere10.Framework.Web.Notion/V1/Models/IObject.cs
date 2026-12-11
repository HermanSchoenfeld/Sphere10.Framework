using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "object")]
[JsonSubType(typeof(Page), ObjectType.PageValue)]
[JsonSubType(typeof(Database), ObjectType.DatabaseValue)]
[JsonSubType(typeof(IBlock), ObjectType.BlockValue)]
[JsonSubType(typeof(User), ObjectType.UserValue)]
[JsonSubType(typeof(PageMarkdownResponse), ObjectType.PageMarkdownValue)]
[JsonFallbackSubType(typeof(UnknownObject))]
public interface IObject {
	[JsonProperty("id")]
	string Id { get; set; }

	[JsonProperty("object")]
	ObjectType Object { get; }
}
