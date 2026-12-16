// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Sphere10.Framework.Application;

/// <summary>
/// A single yes or no. Its value is <see cref="TrueValue"/> when ticked and <see cref="FalseValue"/> or nothing when not, and a
/// required check box has to be ticked, which is how a form asks for consent.
/// </summary>
public class FormCheckBox : FormField {

	/// <summary>The stored value of a ticked check box.</summary>
	public const string TrueValue = "1";

	/// <summary>The stored value of an unticked check box.</summary>
	public const string FalseValue = "0";

	/// <summary>The pair of words a read-only view shows for the value.</summary>
	[XmlIgnore]
	[JsonProperty("convention", DefaultValueHandling = DefaultValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormCheckBoxDisplayConvention Convention { get; set; }

	/// <summary>The <c>convention</c> attribute of the XML syntax, which carries <see cref="Convention"/> as text.</summary>
	[XmlAttribute("convention")]
	public string ConventionText {
		get => FormEnumText.Write(Convention);
		set => Convention = FormEnumText.Read<FormCheckBoxDisplayConvention>(value);
	}

	/// <summary>Whether the check box is ticked.</summary>
	[XmlIgnore]
	public bool Checked {
		get => Value == TrueValue;
		set => Value = value ? TrueValue : FalseValue;
	}

	/// <summary>The word a read-only view shows for the value, by <see cref="Convention"/>.</summary>
	[XmlIgnore]
	public string DisplayText
		=> Convention switch {
			FormCheckBoxDisplayConvention.TrueFalse => Checked ? "True" : "False",
			FormCheckBoxDisplayConvention.OpenClosed => Checked ? "Open" : "Closed",
			FormCheckBoxDisplayConvention.EnabledDisabled => Checked ? "Enabled" : "Disabled",
			FormCheckBoxDisplayConvention.OnOff => Checked ? "On" : "Off",
			FormCheckBoxDisplayConvention.OneZero => Checked ? "One" : "Zero",
			FormCheckBoxDisplayConvention.ActivatedDeactivated => Checked ? "Activated" : "Deactivated",
			_ => Checked ? "Yes" : "No"
		};

	/// <inheritdoc />
	public override bool IsWellFormed(string value) => value is TrueValue or FalseValue;

	/// <inheritdoc />
	public override string GetInvalidMessage(FormMessages messages) => messages.InvalidOption;
}
