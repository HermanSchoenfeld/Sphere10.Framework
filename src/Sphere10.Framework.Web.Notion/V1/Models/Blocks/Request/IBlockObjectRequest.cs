using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface IBlockObjectRequest : IObject, IObjectModificationData {
	[JsonProperty("type")]
	BlockType Type { get; }

	[JsonProperty("has_children")]
	bool HasChildren { get; set; }

	[JsonProperty("parent")]
	IParentOfBlock Parent { get; set; }
}
