using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreatedByDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.CreatedBy;

	[JsonProperty("created_by")]
	public Dictionary<string, object> CreatedBy { get; set; }
}
