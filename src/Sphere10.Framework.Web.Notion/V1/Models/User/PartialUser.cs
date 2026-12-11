using System.Diagnostics.CodeAnalysis;

namespace Sphere10.Framework.Web.Notion.V1;

[SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
public class PartialUser : IObject {
	public string Id { get; set; }

	public ObjectType Object => ObjectType.User;
}
