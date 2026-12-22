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

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>A field that is ticked or not, whose value is <see cref="TrueValue"/> or <see cref="FalseValue"/>.</summary>
public sealed record CheckBox : Field {

	/// <summary>The value of a ticked check box.</summary>
	public const string TrueValue = "1";

	/// <summary>The value of a check box that is not ticked.</summary>
	public const string FalseValue = "0";

	/// <summary>The pair of words a form drawn as answers shows for the value.</summary>
	[XmlIgnore]
	[JsonProperty("convention", DefaultValueHandling = DefaultValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormCheckBoxDisplayConvention Convention { get; init; }

	/// <summary>The <c>convention</c> attribute, which carries <see cref="Convention"/> as text.</summary>
	[XmlAttribute("convention")]
	public string ConventionText {
		get => FormEnumText.Write(Convention);
		init => Convention = FormEnumText.Read<FormCheckBoxDisplayConvention>(value);
	}

	/// <summary>Whether the value is <see cref="TrueValue"/>.</summary>
	[XmlIgnore]
	public bool Checked => Value == TrueValue;
}
