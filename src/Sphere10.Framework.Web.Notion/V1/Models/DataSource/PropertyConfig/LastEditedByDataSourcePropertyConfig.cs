using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class LastEditedByDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.LastEditedBy;

	[JsonProperty("last_edited_by")]
	public Dictionary<string, object> LastEditedBy { get; set; }
}
