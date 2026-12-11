namespace Sphere10.Framework.Web.Notion.V1;

public interface IListUsersQueryParameters : IPaginationParameters {
}

public class ListUsersRequest : IListUsersQueryParameters {
	public string StartCursor { get; set; }

	public int? PageSize { get; set; }
}
