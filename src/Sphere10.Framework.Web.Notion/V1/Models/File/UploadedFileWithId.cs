using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UploadedFileWithId : FileObjectWithName {
	public override string Type => "file_upload";

	[JsonProperty("file_upload")]
	public Info FileUpload { get; set; }

	public class Info {
		[JsonProperty("id")]
		public string Id { get; set; }
	}
}
