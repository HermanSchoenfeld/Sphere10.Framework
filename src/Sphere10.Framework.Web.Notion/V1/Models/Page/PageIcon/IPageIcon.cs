using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(EmojiPageIcon), PageIconTypes.Emoji)]
[JsonSubType(typeof(CustomEmojiPageIcon), PageIconTypes.CustomEmoji)]
[JsonSubType(typeof(FilePageIcon), PageIconTypes.File)]
[JsonSubType(typeof(ExternalPageIcon), PageIconTypes.External)]
[JsonSubType(typeof(IconPageIcon), PageIconTypes.Icon)]
[JsonFallbackSubType(typeof(ExternalPageIcon))]
public interface IPageIcon {
	[JsonProperty("type")]
	string Type { get; set; }
}
