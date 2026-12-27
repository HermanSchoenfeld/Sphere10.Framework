// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>A field of free text, on one line or several.</summary>
public sealed record TextBox : Field {

	/// <summary>Whether the text may run over several lines.</summary>
	[XmlAttribute("multiline"), DefaultValue(false)]
	[JsonProperty("multiline", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool Multiline { get; init; }
}
