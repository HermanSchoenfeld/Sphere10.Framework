using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class PDFUpdateBlock : UpdateBlock {
	[JsonProperty("pdf")]
	public IFileObjectInput PDF { get; set; }
}
