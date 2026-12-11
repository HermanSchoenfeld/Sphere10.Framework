using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PeoplePropertyItem : SimplePropertyItem {
	public override string Type => "people";

	[JsonProperty("people")]
	public User People { get; set; }
}
