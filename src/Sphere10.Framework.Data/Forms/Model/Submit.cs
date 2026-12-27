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

namespace Sphere10.Framework.Data.Forms;

/// <summary>How a form is submitted and what follows: the button's text, the message of a sent form or the page shown instead.</summary>
[JsonObject(MemberSerialization.OptIn)]
public sealed record Submit {

	/// <summary>The name of the submit button, which a <see cref="CaptchaBlock"/> gives to stand in the button's row, or null for none.</summary>
	[XmlAttribute("name")]
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string Name { get; init; }

	/// <summary>The text of the submit button, or null for the renderer's default.</summary>
	[XmlAttribute("text")]
	[JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
	public string Text { get; init; }

	/// <summary>The one-line message shown once the form is sent, or null for the host's. A form's <see cref="Success"/> stands over it.</summary>
	[XmlAttribute("message")]
	[JsonProperty("message", NullValueHandling = NullValueHandling.Ignore)]
	public string Message { get; init; }

	/// <summary>The address the visitor is sent to once the form is sent, which wins over any message.</summary>
	[XmlAttribute("redirect")]
	[JsonProperty("redirect", NullValueHandling = NullValueHandling.Ignore)]
	public string Redirect { get; init; }

	/// <summary>Whether the page keeps what the visitor typed when they leave, so that it is there when they come back.</summary>
	[XmlAttribute("keepDraft"), DefaultValue(false)]
	[JsonProperty("keepDraft", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool KeepDraft { get; init; }
}
