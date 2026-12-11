using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     Phone number property value object.
/// </summary>
public class PhoneNumberPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.PhoneNumber;

	/// <summary>
	///     Phone number value
	/// </summary>
	[JsonProperty("phone_number", NullValueHandling = NullValueHandling.Include)]
	public string PhoneNumber { get; set; }
}
