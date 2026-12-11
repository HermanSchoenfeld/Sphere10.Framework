using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface IUpdateBlock {
	[JsonProperty("in_trash")]
	bool InTrash { get; set; }
}
