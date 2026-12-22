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

/// <summary>Limits the kind and size of an uploaded file: <c>&lt;File accept="image/*,.pdf" maxSize="5MB" /&gt;</c>.</summary>
public sealed record FileRule : Rule {

	/// <summary>
	/// The files accepted, written as a browser's <c>accept</c> attribute. Each comma-separated entry is an extension such as
	/// <c>.pdf</c>, a media type such as <c>application/pdf</c> or a family of them such as <c>image/*</c>. Null accepts any file.
	/// </summary>
	[XmlAttribute("accept")]
	[JsonProperty("accept", NullValueHandling = NullValueHandling.Ignore)]
	public string Accept { get; init; }

	/// <summary>The largest file accepted, as a number of bytes or with a unit of KB, MB or GB, such as <c>5MB</c>. Null sets no limit.</summary>
	[XmlAttribute("maxSize")]
	[JsonProperty("maxSize", NullValueHandling = NullValueHandling.Ignore)]
	public string MaxSize { get; init; }
}