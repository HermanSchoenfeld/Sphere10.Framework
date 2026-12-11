using System;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UploadedFileWithName : FileObjectWithName {
	public override string Type => "file";

	[JsonProperty("file")]
	public Info File { get; set; }

	public class Info {
		[JsonProperty("url")]
		public string Url { get; set; }

		[JsonProperty("expiry_time")]
		public DateTime ExpiryTime { get; set; }
	}
}
