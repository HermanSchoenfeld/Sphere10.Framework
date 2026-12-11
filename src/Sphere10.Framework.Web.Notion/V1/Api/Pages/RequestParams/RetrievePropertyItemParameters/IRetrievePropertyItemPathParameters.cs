using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface IRetrievePropertyItemPathParameters {
	[JsonProperty("page_id")]
	string PageId { get; set; }

	[JsonProperty("property_id")]
	string PropertyId { get; set; }
}
