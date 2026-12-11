// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RichTextMention : RichTextBase {
	public override RichTextType Type => RichTextType.Mention;

	[JsonProperty("mention")]
	public Mention Mention { get; set; }
}

public class Mention {
	[JsonProperty("type")]
	public string Type { get; set; }

	[JsonProperty("user")]
	public User User { get; set; }

	[JsonProperty("page")]
	public ObjectId Page { get; set; }

	[JsonProperty("database")]
	public ObjectId Database { get; set; }

	[JsonProperty("date")]
	public Date Date { get; set; }
}

public class ObjectId {
	[JsonProperty("id")]
	public string Id { get; set; }
}
