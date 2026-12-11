using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PhoneNumberPropertyItem : SimplePropertyItem {
	public override string Type => "phone_number";

	[JsonProperty("phone_number")]
	public string PhoneNumber { get; set; }
}
