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

namespace Sphere10.Framework.Application;

/// <summary>How a form is submitted and what the visitor sees afterwards.</summary>
[JsonObject(MemberSerialization.OptIn)]
public class FormSubmitOptions {

	/// <summary>The text of the submit button.</summary>
	[XmlAttribute("text")]
	[JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
	public string Text { get; set; }

	/// <summary>The message shown in place of the form once a submission is accepted.</summary>
	[XmlAttribute("message")]
	[JsonProperty("message", NullValueHandling = NullValueHandling.Ignore)]
	public string Message { get; set; }

	/// <summary>The address the page moves to once a submission is accepted, in place of showing <see cref="Message"/>.</summary>
	[XmlAttribute("redirect")]
	[JsonProperty("redirect", NullValueHandling = NullValueHandling.Ignore)]
	public string Redirect { get; set; }

	/// <summary>Whether the visitor's browser keeps a half-filled form, so that it is filled in again when the page is opened later.</summary>
	[XmlAttribute("keepDraft")]
	[DefaultValue(false)]
	[JsonProperty("keepDraft", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool KeepDraft { get; set; }
}
