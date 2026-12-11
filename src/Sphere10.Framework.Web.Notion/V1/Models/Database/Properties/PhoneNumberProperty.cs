using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PhoneNumberProperty : Property {
	public override PropertyType Type => PropertyType.PhoneNumber;

	[JsonProperty("phone_number")]
	public Dictionary<string, object> PhoneNumber { get; set; }
}
