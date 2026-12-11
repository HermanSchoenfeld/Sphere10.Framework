using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RefreshTokenRequest : IRefreshTokenBodyParameters, IBasicAuthenticationParameters {
	public string GrantType { get; set; } = "refresh_token";

	public string RefreshToken { get; set; }

	[JsonIgnore]
	public string ClientId { get; set; }

	[JsonIgnore]
	public string ClientSecret { get; set; }
}
