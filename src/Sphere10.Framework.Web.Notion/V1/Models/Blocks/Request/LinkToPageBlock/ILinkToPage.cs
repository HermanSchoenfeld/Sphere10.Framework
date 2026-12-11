using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(LinkPageToPage), "page_id")]
[JsonSubType(typeof(LinkDatabaseToPage), "database_id")]
[JsonSubType(typeof(LinkCommentToPage), "comment_id")]
[JsonFallbackSubType(typeof(LinkPageToPage))]
public interface ILinkToPage {
	[JsonProperty("type")]
	string Type { get; }
}
