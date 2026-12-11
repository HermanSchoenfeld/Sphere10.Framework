using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface IParentOfPageRequest {
	[JsonProperty("type")]
	string Type { get; }
}
