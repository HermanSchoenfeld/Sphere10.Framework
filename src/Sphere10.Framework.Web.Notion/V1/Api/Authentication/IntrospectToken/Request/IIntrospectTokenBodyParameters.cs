using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface IIntrospectTokenBodyParameters {
	/// <summary>
	/// The access token
	/// </summary>
	[JsonProperty(PropertyName = "token")]
	public string Token { get; }
}
