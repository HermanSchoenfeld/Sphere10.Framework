using System.Collections.Generic;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreateCommentRequest : ICreateDiscussionCommentBodyParameters, ICreatePageCommentBodyParameters {
	public string DiscussionId { get; set; }

	public IEnumerable<RichTextBaseInput> RichText { get; set; }

	public ParentPageInput Parent { get; set; }

	public static CreateCommentRequest CreatePageComment(
		ParentPageInput parent,
		IEnumerable<RichTextBaseInput> richText) {
		return new CreateCommentRequest {
			Parent = parent,
			RichText = richText
		};
	}

	public static CreateCommentRequest CreateDiscussionComment(
		string discussionId,
		IEnumerable<RichTextBaseInput> richText) {
		return new CreateCommentRequest {
			DiscussionId = discussionId,
			RichText = richText
		};
	}
}
