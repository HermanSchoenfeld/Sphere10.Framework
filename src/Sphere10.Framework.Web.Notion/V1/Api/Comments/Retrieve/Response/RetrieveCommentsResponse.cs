using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RetrieveCommentsResponse : PaginatedList<Comment> {
	[JsonProperty("comment")]
	public Dictionary<string, object> Comment { get; set; }
}
