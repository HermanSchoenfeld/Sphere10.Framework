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
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// A block of a form that holds a value under its <see cref="Node.Id"/>. The value is always text, in one invariant format per kind of
/// field, so that it is stored and compared the same way whatever drew the form.
/// </summary>
/// <remarks>
/// A field is plain data. What its kind accepts, how its values compare and how a visitor reads them is decided by the field checkers
/// of <c>Sphere10.Framework.Forms</c>.
/// </remarks>
public abstract record Field : Block {

	/// <summary>When the field is shown.</summary>
	[XmlIgnore]
	[JsonProperty("display", Order = -19, DefaultValueHandling = DefaultValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormDisplayPolicy Display { get; init; }

	/// <summary>The <c>display</c> attribute, which carries <see cref="Display"/> as text.</summary>
	[XmlAttribute("display")]
	public string DisplayText { get => FormEnumText.Write(Display); init => Display = FormEnumText.Read<FormDisplayPolicy>(value); }

	/// <summary>The text shown beside the field, which validation messages name the field by.</summary>
	[XmlAttribute("label")]
	[JsonProperty("label", Order = -18, NullValueHandling = NullValueHandling.Ignore)]
	public string Label { get; init; }

	/// <summary>Whether a submission must hold a value for the field.</summary>
	[XmlAttribute("required"), DefaultValue(false)]
	[JsonProperty("required", Order = -17, DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool Required { get; init; }

	/// <summary>The field's value. In a form as written it is the default value, and in a bound form it is the value of the submission.</summary>
	[XmlAttribute("value")]
	[JsonProperty("value", Order = -16, NullValueHandling = NullValueHandling.Ignore)]
	public string Value { get; init; }

	/// <summary>Text shown inside an empty field.</summary>
	[XmlAttribute("placeholder")]
	[JsonProperty("placeholder", Order = -15, NullValueHandling = NullValueHandling.Ignore)]
	public string Placeholder { get; init; }

	/// <summary>A sentence of guidance shown with the field.</summary>
	[XmlAttribute("help")]
	[JsonProperty("help", Order = -14, NullValueHandling = NullValueHandling.Ignore)]
	public string Help { get; init; }

	/// <summary>
	/// The names of the validation rules the field shares with others, separated by spaces. A name is a <see cref="Forms.ValidationRules"/>
	/// of the form or one the host registered. They apply before <see cref="Rules"/>.
	/// </summary>
	[XmlAttribute("validation")]
	[JsonProperty("validation", Order = -13, NullValueHandling = NullValueHandling.Ignore)]
	public string Validation { get; init; }

	/// <summary>The message shown when a required field is empty. The binder fills it from the host's messages when it is not written.</summary>
	[XmlAttribute("requiredMessage")]
	[JsonProperty("requiredMessage", Order = -12, NullValueHandling = NullValueHandling.Ignore)]
	public string RequiredMessage { get; init; }

	/// <summary>The message shown when the value is not what the kind of field accepts. The binder fills it when it is not written.</summary>
	[XmlAttribute("invalidMessage")]
	[JsonProperty("invalidMessage", Order = -11, NullValueHandling = NullValueHandling.Ignore)]
	public string InvalidMessage { get; init; }

	/// <summary>The validation rules written inside the field.</summary>
	[XmlArray("Rules")]
	[XmlArrayItem("Length", typeof(LengthRule))]
	[XmlArrayItem("Pattern", typeof(PatternRule))]
	[XmlArrayItem("Range", typeof(RangeRule))]
	[XmlArrayItem("Count", typeof(CountRule))]
	[XmlArrayItem("EqualTo", typeof(EqualToRule))]
	[XmlArrayItem("File", typeof(FileRule))]
	[XmlArrayItem("Custom", typeof(CustomRule))]
	[JsonProperty("rules", Order = 90)]
	public Rule[] Rules { get; init; } = [];

	/// <summary>Whether <see cref="Rules"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeRules() => Rules is { Length: > 0 };
}
