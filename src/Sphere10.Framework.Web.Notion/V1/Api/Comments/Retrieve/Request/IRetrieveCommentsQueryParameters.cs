using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface IRetrieveCommentsQueryParameters : IPaginationParameters {
	[JsonProperty("block_id")]
	string BlockId { get; set; }
}
