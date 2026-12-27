// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>A field that holds an uploaded file, whose value is the key the receiver stored the file under.</summary>
public abstract record FileField : Field {

	/// <summary>The kinds of file accepted, as an HTML <c>accept</c> list such as <c>image/*,.pdf</c>, or null for the kind's own.</summary>
	[XmlAttribute("accept")]
	[JsonProperty("accept", NullValueHandling = NullValueHandling.Ignore)]
	public string Accept { get; init; }

	/// <summary>The largest file accepted, such as <c>10MB</c>, or null for no limit of the field's own.</summary>
	[XmlAttribute("maxSize")]
	[JsonProperty("maxSize", NullValueHandling = NullValueHandling.Ignore)]
	public string MaxSize { get; init; }
}
