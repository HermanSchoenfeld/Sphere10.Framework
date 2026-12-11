using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ListUsersResponse : PaginatedList<User> {
	[JsonProperty("user")]
	public Dictionary<string, object> User { get; set; }
}
