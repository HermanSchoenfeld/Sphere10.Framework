using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FileUploadPageCoverRequest : IPageCoverRequest {
	public string Type { get; set; } = PageCoverRequestTypes.FileUpload;

	[JsonProperty(PageCoverRequestTypes.FileUpload)]
	public Info File { get; set; }

	public class Info {
		/// <summary>
		/// The ID of a FileUpload object that has the status `uploaded`.
		/// </summary>
		[JsonProperty("id")]
		public string Id { get; set; }
	}
}
