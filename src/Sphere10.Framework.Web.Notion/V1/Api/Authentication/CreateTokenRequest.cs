using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreateTokenRequest : ICreateTokenBodyParameters, IBasicAuthenticationParameters {
	public string GrantType => "authorization_code";

	public string Code { get; set; }

	public string RedirectUri { get; set; }

	public ExternalAccount ExternalAccount { get; set; }

	[JsonIgnore]
	public string ClientId { get; set; }

	[JsonIgnore]
	public string ClientSecret { get; set; }
}
