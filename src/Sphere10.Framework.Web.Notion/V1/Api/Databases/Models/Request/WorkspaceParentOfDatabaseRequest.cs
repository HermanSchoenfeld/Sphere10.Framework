using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class WorkspaceParentOfDatabaseRequest : IParentOfDatabaseRequest {
	[JsonProperty("type")]
	public string Type => "workspace";

	[JsonProperty("workspace")]
	public bool Workspace => true;
}
