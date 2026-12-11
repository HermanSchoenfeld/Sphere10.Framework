using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.Notion.V1;

public enum QueryResultType {
	[EnumMember(Value = null)]
	Unknown,

	[EnumMember(Value = "page")]
	Page,

	[EnumMember(Value = "data_source")]
	DataSource
}
