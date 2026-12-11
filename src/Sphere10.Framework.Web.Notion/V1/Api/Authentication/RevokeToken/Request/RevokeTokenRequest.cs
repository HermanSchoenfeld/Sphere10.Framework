using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RevokeTokenRequest : IRevokeTokenBodyParameters, IBasicAuthenticationParameters {
	public string Token { get; set; }

	[JsonIgnore]
	public string ClientId { get; set; }

	[JsonIgnore]
	public string ClientSecret { get; set; }
}
