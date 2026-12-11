using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

internal class NotionApiErrorResponse {
	[JsonProperty("code")]
	public NotionAPIErrorCode ErrorCode { get; set; }

	[JsonProperty("message")]
	public string Message { get; set; }
}
