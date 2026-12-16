// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>A static link between the fields of a form. Its element keeps SH2's name, <c>HtmlBox</c>.</summary>
public class FormHtmlLink : FormControl {

	/// <summary>The text of the link.</summary>
	[XmlAttribute("text")]
	[JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
	public string Text { get; set; }

	/// <summary>The address the link opens.</summary>
	[XmlAttribute("url")]
	[JsonProperty("url", NullValueHandling = NullValueHandling.Ignore)]
	public string Url { get; set; }
}
