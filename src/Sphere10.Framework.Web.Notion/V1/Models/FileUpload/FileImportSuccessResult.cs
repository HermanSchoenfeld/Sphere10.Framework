using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FileImportSuccessResult : FileImportResult {
	public override string Type => "success";

	[JsonProperty("success")]
	public Dictionary<string, object> Success { get; set; }
}
