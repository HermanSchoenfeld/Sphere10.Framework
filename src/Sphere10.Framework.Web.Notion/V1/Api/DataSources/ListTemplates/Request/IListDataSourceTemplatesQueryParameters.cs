using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface IListDataSourceTemplatesQueryParameters : IPaginationParameters {
	/// <summary>
	/// Filter templates by name (case-insensitive substring match).
	/// </summary>
	[JsonProperty("name")]
	string Name { get; set; }
}
