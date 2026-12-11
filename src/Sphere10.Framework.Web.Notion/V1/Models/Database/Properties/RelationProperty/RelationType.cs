using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.Notion.V1;

public enum RelationType {
	[EnumMember(Value = "single_property")]
	Single,

	[EnumMember(Value = "dual_property")]
	Dual
}
