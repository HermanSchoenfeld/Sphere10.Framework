using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ExternalFileInput : IFileObjectInput {
	[JsonProperty("external")]
	public Data External { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; }

	[JsonProperty("caption")]
	public IEnumerable<RichTextBaseInput> Caption { get; set; }

	public class Data {
		[JsonProperty("url")]
		public string Url { get; set; }
	}
}
