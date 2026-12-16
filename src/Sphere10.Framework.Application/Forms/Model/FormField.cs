// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Globalization;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>
/// A control that holds a value under its <see cref="FormControl.ID"/>. The value is always text, in one invariant format per kind
/// of field, so that it is stored and compared the same way whatever drew the form.
/// </summary>
/// <remarks>
/// A kind of field overrides <see cref="IsWellFormed"/> for the check its kind implies, such as an email address, and
/// <see cref="TryGetComparable"/> and <see cref="FormatForReading"/> when its values are not numbers.
/// </remarks>
public abstract class FormField : FormControl {

	/// <summary>The text shown beside the field, which validation messages name the field by.</summary>
	[XmlAttribute("label")]
	[JsonProperty("label", Order = -18, NullValueHandling = NullValueHandling.Ignore)]
	public string Label { get; set; }

	/// <summary>Whether a submission must hold a value for the field.</summary>
	[XmlAttribute("required")]
	[DefaultValue(false)]
	[JsonProperty("required", Order = -17, DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool Required { get; set; }

	/// <summary>The field's value. In a definition it is the default value, and in a bound form it is the value of the submission.</summary>
	[XmlAttribute("value")]
	[JsonProperty("value", Order = -16, NullValueHandling = NullValueHandling.Ignore)]
	public string Value { get; set; }

	/// <summary>Text shown inside an empty field.</summary>
	[XmlAttribute("placeholder")]
	[JsonProperty("placeholder", Order = -15, NullValueHandling = NullValueHandling.Ignore)]
	public string Placeholder { get; set; }

	/// <summary>A sentence of guidance shown with the field.</summary>
	[XmlAttribute("help")]
	[JsonProperty("help", Order = -14, NullValueHandling = NullValueHandling.Ignore)]
	public string Help { get; set; }

	/// <summary>
	/// The names of the validation rules the field shares with others, separated by spaces. A name is a
	/// <see cref="FormValidationRules"/> of the form or one the host registered. They apply before <see cref="Rules"/>.
	/// </summary>
	[XmlAttribute("validation")]
	[JsonProperty("validation", Order = -13, NullValueHandling = NullValueHandling.Ignore)]
	public string Validation { get; set; }

	/// <summary>The message shown when a required field is empty. The binder fills it from the host's messages when it is not written.</summary>
	[XmlAttribute("requiredMessage")]
	[JsonProperty("requiredMessage", Order = -12, NullValueHandling = NullValueHandling.Ignore)]
	public string RequiredMessage { get; set; }

	/// <summary>The message shown when the value is not what the kind of field accepts. The binder fills it when it is not written.</summary>
	[XmlAttribute("invalidMessage")]
	[JsonProperty("invalidMessage", Order = -11, NullValueHandling = NullValueHandling.Ignore)]
	public string InvalidMessage { get; set; }

	/// <summary>The validation rules written inside the field.</summary>
	[XmlArray("Rules")]
	[XmlArrayItem("Length", typeof(FormLengthRule))]
	[XmlArrayItem("Pattern", typeof(FormPatternRule))]
	[XmlArrayItem("Range", typeof(FormRangeRule))]
	[XmlArrayItem("Count", typeof(FormCountRule))]
	[XmlArrayItem("EqualTo", typeof(FormEqualToRule))]
	[XmlArrayItem("File", typeof(FormFileRule))]
	[XmlArrayItem("Custom", typeof(FormCustomRule))]
	[JsonProperty("rules", Order = 90)]
	public FormRule[] Rules { get; set => field = value ?? Array.Empty<FormRule>(); } = Array.Empty<FormRule>();

	/// <summary>Whether <see cref="Rules"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeRules() => Rules.Length > 0;

	/// <summary>Whether a value that is not empty is what this kind of field accepts.</summary>
	/// <param name="value">The value, which is never null or empty.</param>
	public virtual bool IsWellFormed(string value) => true;

	/// <summary>The message for a value that <see cref="IsWellFormed"/> rejects, or null for a kind of field that accepts any text.</summary>
	/// <param name="messages">The host's message texts.</param>
	public virtual string GetInvalidMessage(FormMessages messages) => null;

	/// <summary>Reads a value of the field, or a limit written for it, as something a range can compare.</summary>
	/// <param name="text">The text to read, in the field's invariant format.</param>
	/// <param name="comparable">The value, which is a number unless the kind of field says otherwise.</param>
	public virtual bool TryGetComparable(string text, out IComparable comparable) {
		// A number is the default, because text has no order a visitor would expect.
		var parsed = decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number);
		comparable = number;
		return parsed;
	}

	/// <summary>Writes a value of the field, or a limit written for it, as a visitor reads it in a message.</summary>
	/// <param name="text">The text, in the field's invariant format.</param>
	public virtual string FormatForReading(string text) => text;
}
