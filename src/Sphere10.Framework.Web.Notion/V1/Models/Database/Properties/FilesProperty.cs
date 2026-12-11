using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FilesProperty : Property {
	public override PropertyType Type => PropertyType.Files;

	[JsonProperty("files")]
	public Dictionary<string, object> Files { get; set; }
}
