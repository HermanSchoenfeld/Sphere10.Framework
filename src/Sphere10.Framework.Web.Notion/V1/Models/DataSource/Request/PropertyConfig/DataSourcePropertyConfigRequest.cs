using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class DataSourcePropertyConfigRequest {
	[JsonProperty("type")]
	public virtual string Type { get; set; }

	[JsonProperty("description")]
	public string Description { get; set; }

	/// <summary>
	/// Additional data for future compatibility
	/// If you encounter properties that are not yet supported, please open an issue on GitHub.
	/// </summary>
	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}
