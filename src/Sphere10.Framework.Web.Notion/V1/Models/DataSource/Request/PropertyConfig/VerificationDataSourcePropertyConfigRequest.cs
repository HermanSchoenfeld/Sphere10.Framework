using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class VerificationDataSourcePropertyConfigRequest : DataSourcePropertyConfigRequest {
	[JsonProperty("type")]
	public override string Type => "verification";

	[JsonProperty("verification")]
	public IDictionary<string, object> Verification { get; set; }
}
