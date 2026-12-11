using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(UserOwner), "user")]
[JsonSubType(typeof(WorkspaceIntegrationOwner), "workspace")]
[JsonFallbackSubType(typeof(WorkspaceIntegrationOwner))]
public interface IBotOwner {
	[JsonProperty("type")]
	string Type { get; set; }
}
