using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RichTextDataSourcePropertyConfigRequest : DataSourcePropertyConfigRequest {
	[JsonProperty("type")]
	public override string Type => "rich_text";

	[JsonProperty("rich_text")]
	public IDictionary<string, object> RichText { get; set; }
}
