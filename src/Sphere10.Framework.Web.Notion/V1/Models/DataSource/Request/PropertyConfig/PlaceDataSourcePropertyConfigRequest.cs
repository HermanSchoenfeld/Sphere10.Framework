using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PlaceDataSourcePropertyConfigRequest : DataSourcePropertyConfigRequest {
	[JsonProperty("type")]
	public override string Type => "place";

	[JsonProperty("place")]
	public IDictionary<string, object> Place { get; set; }
}
