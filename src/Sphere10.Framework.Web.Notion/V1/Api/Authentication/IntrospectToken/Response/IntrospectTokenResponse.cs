using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class IntrospectTokenResponse {
	[JsonProperty("active")]
	public bool IsActive { get; set; }

	[JsonProperty("scope")]
	public string Scope { get; set; }

	[JsonProperty("iat")]
	public long Iat { get; set; }
}
