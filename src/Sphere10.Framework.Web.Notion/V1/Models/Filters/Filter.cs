using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class Filter {
}

public class SinglePropertyFilter : Filter {
	[JsonProperty("property")]
	public string Property { get; set; }
}

public class CompoundFilter : Filter {
	public CompoundFilter(List<Filter> or = null, List<Filter> and = null) {
		Or = or;
		And = and;
	}

	[JsonProperty("or")]
	public List<Filter> Or { get; set; }

	[JsonProperty("and")]
	public List<Filter> And { get; set; }
}
