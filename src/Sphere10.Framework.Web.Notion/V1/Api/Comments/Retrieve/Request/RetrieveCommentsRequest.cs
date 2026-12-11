namespace Sphere10.Framework.Web.Notion.V1;

public class RetrieveCommentsRequest : IRetrieveCommentsQueryParameters {
	public string BlockId { get; set; }

	public string StartCursor { get; set; }

	public int? PageSize { get; set; }
}
