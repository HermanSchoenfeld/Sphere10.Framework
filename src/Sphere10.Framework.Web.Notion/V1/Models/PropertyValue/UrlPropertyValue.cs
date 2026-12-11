using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     URL property value object.
/// </summary>
public class UrlPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Url;

	/// <summary>
	///     Describes a web address
	/// </summary>
	[JsonProperty("url", NullValueHandling = NullValueHandling.Include)]
	public string Url { get; set; }
}
