using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PhoneNumberDataSourcePropertyConfigRequest : DataSourcePropertyConfigRequest {
	[JsonProperty("type")]
	public override string Type => "phone_number";

	[JsonProperty("phone_number")]
	public IDictionary<string, object> PhoneNumber { get; set; }
}
