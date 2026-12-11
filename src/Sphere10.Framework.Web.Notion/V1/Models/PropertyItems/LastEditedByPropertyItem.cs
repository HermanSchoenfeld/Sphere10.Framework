using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class LastEditedByPropertyItem : SimplePropertyItem {
	public override string Type => "last_edited_by";

	[JsonProperty("last_edited_by")]
	public User LastEditedBy { get; set; }
}
