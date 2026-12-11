namespace Sphere10.Framework.Web.Notion.V1;

public class ListFileUploadsRequest : IListFileUploadsQueryParameters {
	public string Status { get; set; }
	public string StartCursor { get; set; }
	public int? PageSize { get; set; }
}
