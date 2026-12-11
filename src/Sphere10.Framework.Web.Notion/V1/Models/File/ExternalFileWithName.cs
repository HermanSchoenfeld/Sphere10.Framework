using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ExternalFileWithName : FileObjectWithName {
	public override string Type => "external";

	[JsonProperty("external")]
	public Info External { get; set; }

	public class Info {
		[JsonProperty("url")]
		public string Url { get; set; }
	}
}
