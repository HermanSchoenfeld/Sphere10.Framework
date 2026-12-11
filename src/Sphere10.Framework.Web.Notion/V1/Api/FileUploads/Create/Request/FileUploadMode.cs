using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.Notion.V1;

public enum FileUploadMode {
	[EnumMember(Value = "single_part")]
	SinglePart,

	[EnumMember(Value = "multi_part")]
	MultiPart,

	[EnumMember(Value = "external_url")]
	ExternalUrl
}
