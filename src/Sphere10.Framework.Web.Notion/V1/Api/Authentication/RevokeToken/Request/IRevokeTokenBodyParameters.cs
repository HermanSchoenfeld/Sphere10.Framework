using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface IRevokeTokenBodyParameters {
	/// <summary>
	/// The token to be revoked.
	/// </summary>
	[JsonProperty("token")]
	string Token { get; set; }
}
