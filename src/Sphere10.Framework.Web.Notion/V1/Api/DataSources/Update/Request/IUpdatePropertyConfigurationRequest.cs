using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Non-generic base interface for update property configuration requests.
/// This allows different property types to be stored in the same collection.
/// </summary>
[JsonConverter(typeof(UpdatePropertyConfigurationRequestConverterFactory))]
public interface IUpdatePropertyConfigurationRequest {
	[JsonProperty("name")]
	string Name { get; set; }
}
