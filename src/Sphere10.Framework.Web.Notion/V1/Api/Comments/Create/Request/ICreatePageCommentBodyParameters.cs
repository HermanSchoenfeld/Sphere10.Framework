using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface ICreatePageCommentBodyParameters : ICreateCommentsBodyParameters {
	[JsonProperty("parent")]
	public ParentPageInput Parent { get; set; }
}
