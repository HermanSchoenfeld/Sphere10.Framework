// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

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
