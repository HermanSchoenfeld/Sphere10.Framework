using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RetrieveChildrenResponse : PaginatedList<IBlock> {
	[JsonProperty("block")]
	public Dictionary<string, object> Block { get; set; }
}
