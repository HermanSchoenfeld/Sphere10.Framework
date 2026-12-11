using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Sphere10.Framework.Web.Notion.V1;

public class SearchFilter {
	[JsonConverter(typeof(StringEnumConverter))]
	public SearchObjectType Value { get; set; }

	public string Property => "object";
}
