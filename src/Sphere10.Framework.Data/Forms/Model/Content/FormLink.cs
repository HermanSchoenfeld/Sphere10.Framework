// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Data.Forms;

/// <summary>A link, the element <c>&lt;Link&gt;</c>. Its address may hold the form's tokens, which the binder fills in.</summary>
[XmlRoot("Link")]
public sealed record FormLink : FormInlineContainer {

	/// <summary>The address the link goes to.</summary>
	[XmlAttribute("url"), DefaultValue(""), JsonProperty("url", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public string Url { get; init; } = "";
}
