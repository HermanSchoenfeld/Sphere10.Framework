namespace Sphere10.Framework.Web.Notion.V1;

public class MovePageRequest : IMovePagePathParameters, IMovePageBodyParameters {
	public string PageId { get; set; }
	public MovePageParent Parent { get; set; }
}
