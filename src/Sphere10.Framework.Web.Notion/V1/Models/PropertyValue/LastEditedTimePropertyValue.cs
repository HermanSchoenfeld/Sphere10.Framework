using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     Last edited time property value object.
/// </summary>
public class LastEditedTimePropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.LastEditedTime;

	/// <summary>
	///     The date and time when this page was last updated.
	/// </summary>
	[JsonProperty("last_edited_time")]
	public string LastEditedTime { get; set; }
}
