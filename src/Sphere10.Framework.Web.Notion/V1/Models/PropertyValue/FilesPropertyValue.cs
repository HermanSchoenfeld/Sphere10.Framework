using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     File property value object.
/// </summary>
public class FilesPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Files;

	/// <summary>
	///     Array of File Object with name.
	/// </summary>
	[JsonProperty("files")]
	public List<FileObjectWithName> Files { get; set; }
}
