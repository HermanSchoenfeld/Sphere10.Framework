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

[JsonConverter(typeof(JsonSubTypeConverter), "object")]
[JsonSubType(typeof(Page), ObjectType.PageValue)]
[JsonSubType(typeof(Database), ObjectType.DatabaseValue)]
[JsonSubType(typeof(IBlock), ObjectType.BlockValue)]
[JsonSubType(typeof(User), ObjectType.UserValue)]
[JsonSubType(typeof(PageMarkdownResponse), ObjectType.PageMarkdownValue)]
[JsonFallbackSubType(typeof(UnknownObject))]
public interface IObject {
	[JsonProperty("id")]
	string Id { get; set; }

	[JsonProperty("object")]
	ObjectType Object { get; }
}
