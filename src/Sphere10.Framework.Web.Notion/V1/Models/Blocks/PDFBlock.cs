using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class PDFBlock : Block, IColumnChildrenBlock, INonColumnBlock {
	[JsonProperty("pdf")]
	public FileObject PDF { get; set; }

	public override BlockType Type => BlockType.PDF;
}
