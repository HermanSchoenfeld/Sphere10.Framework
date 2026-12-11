using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class TableRowUpdateBlock : UpdateBlock {
	[JsonProperty("table_row")]
	public Info TableRow { get; set; }

	public class Info {
		[JsonProperty("cells")]
		public IEnumerable<IEnumerable<RichTextTextInput>> Cells { get; set; }
	}
}
