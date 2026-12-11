using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreatedByPropertyItem : SimplePropertyItem {
	public override string Type => "created_by";

	[JsonProperty("created_by")]
	public User CreatedBy { get; set; }
}
