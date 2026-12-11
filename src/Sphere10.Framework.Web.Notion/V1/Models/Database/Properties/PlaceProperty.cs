using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PlaceProperty : Property {
	public override PropertyType Type => PropertyType.Place;

	[JsonProperty("place")]
	public Dictionary<string, object> Place { get; set; }
}
