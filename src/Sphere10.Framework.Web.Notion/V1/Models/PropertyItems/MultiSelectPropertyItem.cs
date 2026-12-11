using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class MultiSelectPropertyItem : SimplePropertyItem {
	public override string Type => "multi_select";

	[JsonProperty("multi_select")]
	public IEnumerable<SelectOption> MultiSelect { get; set; }
}
