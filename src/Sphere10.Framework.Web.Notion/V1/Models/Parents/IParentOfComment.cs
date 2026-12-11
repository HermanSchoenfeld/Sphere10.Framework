using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(PageParent), ParentTypes.Page)]
[JsonSubType(typeof(BlockParent), ParentTypes.Block)]
[JsonFallbackSubType(typeof(BlockParent))]
public interface IParentOfComment {
	[JsonProperty("type")]
	string Type { get; set; }
}
