using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     Last edited by property value object.
/// </summary>
public class LastEditedByPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.LastEditedBy;

	/// <summary>
	///     Describes the user who last updated this page.
	/// </summary>
	[JsonProperty("last_edited_by")]
	public User LastEditedBy { get; set; }
}
