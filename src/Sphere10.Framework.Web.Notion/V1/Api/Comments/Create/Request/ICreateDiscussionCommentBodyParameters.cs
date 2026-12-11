using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface ICreateDiscussionCommentBodyParameters : ICreateCommentsBodyParameters {
	[JsonProperty("discussion_id")]
	public string DiscussionId { get; set; }
}
