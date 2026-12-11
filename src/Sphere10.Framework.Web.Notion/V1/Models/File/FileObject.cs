using System.Collections.Generic;
using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(UploadedFile), "file")]
[JsonSubType(typeof(NewFileUpload), "file_upload")]
[JsonSubType(typeof(ExternalFile), "external")]
[JsonFallbackSubType(typeof(FileObject))]
public abstract class FileObject {
	[JsonProperty("caption")]
	public IEnumerable<RichTextBase> Caption { get; set; }

	/// <summary>
	/// The name of the file block, as shown in the Notion UI. Note that the UI may auto-append .pdf or other extensions.
	/// </summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	[JsonProperty("type")]
	public virtual string Type { get; set; }
}
