using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.Notion.V1;

public enum SearchObjectType {
	[EnumMember(Value = "page")]
	Page,

	[EnumMember(Value = "data_source")]
	DataSource
}
