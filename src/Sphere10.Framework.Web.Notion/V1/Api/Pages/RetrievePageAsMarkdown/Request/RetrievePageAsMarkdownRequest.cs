namespace Sphere10.Framework.Web.Notion.V1;

public class RetrievePageAsMarkdownRequest :
	IRetrievePageAsMarkdownPathParameters,
	IRetrievePageAsMarkdownQueryParameters {
	public string PageId { get; set; }
	public bool IncludeTranscript { get; set; }
}
