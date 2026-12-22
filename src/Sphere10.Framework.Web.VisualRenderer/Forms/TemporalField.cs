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

/// <summary>A field whose value is a date, a time or both, written in the kind's invariant format.</summary>
public abstract record TemporalField : Field {

	/// <summary>The .NET format a form drawn as answers writes the value in, or null for the kind's own.</summary>
	[XmlAttribute("format")]
	[JsonProperty("format", NullValueHandling = NullValueHandling.Ignore)]
	public string Format { get; init; }
}
