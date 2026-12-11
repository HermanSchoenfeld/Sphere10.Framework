using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface ICreateCommentsBodyParameters {
	[JsonProperty("rich_text")]
	public IEnumerable<RichTextBaseInput> RichText { get; set; }
}
