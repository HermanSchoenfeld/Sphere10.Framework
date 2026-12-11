using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     Email property value object.
/// </summary>
public class EmailPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Email;

	/// <summary>
	///     Describes an email address.
	/// </summary>
	[JsonProperty("email", NullValueHandling = NullValueHandling.Include)]
	public string Email { get; set; }
}
