using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FileImportErrorResult : FileImportResult {
	public override string Type => "error";

	[JsonProperty("error")]
	public FileImportError Error { get; set; }
}
