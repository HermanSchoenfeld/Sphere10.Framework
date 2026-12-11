using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DatasourceParent : IParentOfDatasource, IParentOfBlock, IParentOfPage {
	public string Type { get; set; } = ParentTypes.Datasource;

	[JsonProperty(ParentTypes.Datasource)]
	public string DataSourceId { get; set; }

	[JsonProperty(ParentTypes.Database)]
	public string DatabaseId { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
