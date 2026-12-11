using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(DatabaseParent), ParentTypes.Database)]
[JsonSubType(typeof(DatasourceParent), ParentTypes.Datasource)]
[JsonSubType(typeof(PageParent), ParentTypes.Page)]
[JsonSubType(typeof(BlockParent), ParentTypes.Block)]
[JsonSubType(typeof(WorkspaceParent), ParentTypes.Workspace)]
[JsonFallbackSubType(typeof(BlockParent))]
public interface IParentOfBlock {
	[JsonProperty("type")]
	string Type { get; set; }
}
