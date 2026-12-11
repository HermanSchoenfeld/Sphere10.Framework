namespace Sphere10.Framework.Web.Notion.V1;

public class ListEmojisRequest : IListEmojisQueryParameters {
	public string StartCursor { get; set; }

	public int? PageSize { get; set; }
}
