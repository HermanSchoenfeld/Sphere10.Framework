using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class VerificationProperty : Property {
	public override PropertyType Type => PropertyType.Verification;

	[JsonProperty("verification")]
	public Dictionary<string, object> Verification { get; set; }
}
