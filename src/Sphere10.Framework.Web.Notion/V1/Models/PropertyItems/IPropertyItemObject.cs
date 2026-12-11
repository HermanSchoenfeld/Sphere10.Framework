using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "object")]
[JsonSubType(typeof(SimplePropertyItem), "property_item")]
[JsonSubType(typeof(ListPropertyItem), "list")]
[JsonFallbackSubType(typeof(SimplePropertyItem))]
public interface IPropertyItemObject {
	[JsonProperty("object")]
	string Object { get; }

	[JsonProperty("type")]
	string Type { get; }

	[JsonProperty("id")]
	string Id { get; }

	/// <summary>
	///     Only present in paginated property values with another page of results. If present, the url the user can request to
	///     get the next page of results.
	/// </summary>
	[JsonProperty("next_url")]
	string NextURL { get; }
}
