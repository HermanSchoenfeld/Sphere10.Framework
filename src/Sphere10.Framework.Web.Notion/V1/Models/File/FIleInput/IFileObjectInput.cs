using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface IFileObjectInput {
	[JsonProperty("name")]
	public string Name { get; set; }

	[JsonProperty("caption")]
	public IEnumerable<RichTextBaseInput> Caption { get; set; }
}
