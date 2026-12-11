using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FilesPropertyItem : SimplePropertyItem {
	public override string Type => "files";

	[JsonProperty("files")]
	public IEnumerable<FileObjectWithName> Files { get; set; }
}
