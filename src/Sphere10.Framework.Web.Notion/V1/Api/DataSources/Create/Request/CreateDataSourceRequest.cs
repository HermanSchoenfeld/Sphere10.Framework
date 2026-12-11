using System.Collections.Generic;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreateDataSourceRequest : ICreateDataSourceBodyParameters {
	public IParentOfDataSourceRequest Parent { get; set; }
	public IDictionary<string, DataSourcePropertyConfigRequest> Properties { get; set; }
	public IEnumerable<RichTextBaseInput> Title { get; set; }
	public IPageIconRequest Icon { get; set; }
}
