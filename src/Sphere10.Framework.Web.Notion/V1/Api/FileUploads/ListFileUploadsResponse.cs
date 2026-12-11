using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ListFileUploadsResponse : PaginatedList<FileUpload> {
	[JsonProperty("file_uploads")]
	public Dictionary<string, object> FileUploads { get; set; }
}
