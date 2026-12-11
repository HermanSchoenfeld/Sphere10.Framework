using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FilePageCover : IPageCover {
	public string Type { get; set; } = "file";

	[JsonProperty("file")]
	public InternalFileInfo File { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
