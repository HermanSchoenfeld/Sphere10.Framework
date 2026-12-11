using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.Notion.V1;

[SuppressMessage("ReSharper", "UnusedMember.Global")]
public enum Direction {
	[EnumMember(Value = null)]
	Unknown,

	[EnumMember(Value = "ascending")]
	Ascending,

	[EnumMember(Value = "descending")]
	Descending
}
