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

/// <summary>A static picture between the fields of a form, taken from an address or from the host's file store.</summary>
public class FormImage : FormControl {

	/// <summary>The address of the picture, when it is not a stored file.</summary>
	[XmlAttribute("url")]
	[JsonProperty("url", NullValueHandling = NullValueHandling.Ignore)]
	public string Url { get; set; }

	/// <summary>The key or label of the picture in the host's file store, when it has no address.</summary>
	[XmlAttribute("file")]
	[JsonProperty("file", NullValueHandling = NullValueHandling.Ignore)]
	public string File { get; set; }

	/// <summary>The text that stands in for the picture where it cannot be shown.</summary>
	[XmlAttribute("alt")]
	[JsonProperty("alt", NullValueHandling = NullValueHandling.Ignore)]
	public string Alt { get; set; }
}
