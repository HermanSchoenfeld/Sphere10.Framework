using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class IntrospectTokenRequest : IIntrospectTokenBodyParameters, IBasicAuthenticationParameters {
	public string Token { get; set; }

	[JsonIgnore]
	public string ClientId { get; set; }

	[JsonIgnore]
	public string ClientSecret { get; set; }
}
