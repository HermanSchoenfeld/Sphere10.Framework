using System;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreatedTimePropertyItem : SimplePropertyItem {
	public override string Type => "created_time";

	[JsonProperty("created_time")]
	public DateTime CreatedTime { get; set; }
}
