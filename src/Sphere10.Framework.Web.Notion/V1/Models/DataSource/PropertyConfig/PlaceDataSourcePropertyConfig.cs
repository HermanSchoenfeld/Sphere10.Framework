using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PlaceDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Place;

	[JsonProperty("place")]
	public Dictionary<string, object> Place { get; set; }
}
