using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class WorkspaceIntegrationOwner : IBotOwner {
	[JsonProperty("workspace")]
	public bool Workspace { get; set; }

	public string Type { get; set; }
}
