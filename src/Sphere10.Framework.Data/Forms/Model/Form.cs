// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;
using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// A form as its author writes it: the sections with their fields and blocks, the data sources and the shared validation rules the
/// fields name, how the form is submitted, and the message shown once it is sent. In markup it is <c>&lt;Form&gt;</c>, the root of a
/// form or a block of a page. <see cref="FormMarkup"/> reads and writes it as XML and as JSON.
/// </summary>
/// <remarks>
/// A form holds no values of a submission, and it is plain data. <see cref="FormBinder"/> binds it and <see cref="FormValidator"/> checks
/// it. Drawing it is the Visual Renderer's, whose <c>FormPreparer</c> turns it into the <c>FormView</c> the renderer draws.
/// </remarks>
[XmlRoot("Form")]
[JsonObject(MemberSerialization.OptIn)]
[JsonConverter(typeof(JsonSubTypeConverter))]
public sealed record Form : FormBlock {

	/// <summary>The name <see cref="WithCaptcha"/> gives a submit button that has none, so that the captcha it adds can name the button.</summary>
	public const string CaptchaSubmitName = "send";

	/// <summary>The name the form is stored and submitted under.</summary>
	[XmlAttribute("name")]
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string Name { get; init; }

	/// <summary>The version of the form, which a submission records beside the name.</summary>
	[XmlAttribute("version")]
	[JsonProperty("version", NullValueHandling = NullValueHandling.Ignore)]
	public string Version { get; init; }

	/// <summary>The heading of the form.</summary>
	[XmlAttribute("title")]
	[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
	public string Title { get; init; }

	/// <summary>Text under the heading.</summary>
	[XmlAttribute("description")]
	[JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
	public string Description { get; init; }

	/// <summary>A one-line template of a submission, such as <c>{FirstName} {LastName}</c>, whose tokens are field identifiers.</summary>
	[XmlAttribute("summary")]
	[JsonProperty("summary", NullValueHandling = NullValueHandling.Ignore)]
	public string Summary { get; init; }

	/// <summary>The declared data sources that choice fields and repeaters name.</summary>
	[XmlArray("DataSources")]
	[XmlArrayItem("DataSource")]
	[JsonProperty("dataSources")]
	public DataSource[] DataSources { get; init; } = [];

	/// <summary>The named validation rules that fields share through their <c>validation</c> attribute.</summary>
	[XmlElement("ValidationRules")]
	[JsonProperty("validationRules")]
	public ValidationRules[] ValidationRules { get; init; } = [];

	/// <summary>The sections of the form, in the order they are drawn.</summary>
	[XmlElement("Section")]
	[JsonProperty("sections")]
	public FormSection[] Sections { get; init; } = [];

	/// <summary>How the form is submitted, or null for the renderer's defaults.</summary>
	[XmlElement("Submit")]
	[JsonProperty("submit", NullValueHandling = NullValueHandling.Ignore)]
	public Submit Submit { get; init; }

	/// <summary>
	/// What a visitor sees once the form is sent, with <c>{Field}</c> tokens that the receiver fills from the answers, or null for the
	/// one-line <see cref="Forms.Submit.Message"/>. A redirect wins over both.
	/// </summary>
	[XmlElement("Success")]
	[JsonProperty("success", NullValueHandling = NullValueHandling.Ignore)]
	public Success Success { get; init; }

	/// <summary>The heading written as an element, as forms were written before it became an attribute.</summary>
	[XmlElement("Title"), EditorBrowsable(EditorBrowsableState.Never)]
	public string TitleElement { get => null; init => Title = value; }

	/// <summary>The description written as an element, as forms were written before it became an attribute.</summary>
	[XmlElement("Description"), EditorBrowsable(EditorBrowsableState.Never)]
	public string DescriptionElement { get => null; init => Description = value; }

	/// <summary>The summary written as an element, as forms were written before it became an attribute.</summary>
	[XmlElement("Summary"), EditorBrowsable(EditorBrowsableState.Never)]
	public string SummaryElement { get => null; init => Summary = value; }

	/// <summary>The data sources written directly in the form, as forms were written before they had a wrapper.</summary>
	[XmlElement("DataSource"), EditorBrowsable(EditorBrowsableState.Never)]
	public DataSource[] DataSourceElements { get => null; init => DataSources = [.. DataSources, .. value ?? []]; }

	/// <summary>Whether <see cref="DataSources"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeDataSources() => DataSources is { Length: > 0 };

	/// <summary>Whether <see cref="ValidationRules"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeValidationRules() => ValidationRules is { Length: > 0 };

	/// <summary>Every block of the form's sections, the sections included, in the order a reader meets them.</summary>
	public IEnumerable<FormBlock> GetAllBlocks() => Sections.Where(section => section != null).SelectMany(FormTree.SelfAndDescendants);

	/// <summary>Every field of the form, in the order a reader meets them.</summary>
	public IEnumerable<Field> GetAllFields() => GetAllBlocks().OfType<Field>();

	/// <summary>Whether the form holds a <see cref="CaptchaBlock"/>, which makes a form to fill in show a captcha.</summary>
	public bool HasCaptcha() => GetAllBlocks().OfType<CaptchaBlock>().Any();

	/// <summary>
	/// Returns the form with a captcha: the form itself when it holds one, and otherwise the form with a captcha beside its submit button.
	/// A host whose forms service checks a captcha for every form adds it this way before binding, so that a form written without one still
	/// shows it.
	/// </summary>
	/// <remarks>
	/// The captcha joins the last section a visitor sees, though it is drawn in the button's row, so the form reads as an author would write
	/// it. A section shown <see cref="FormDisplayPolicy.Hidden"/> is left out of a form to fill in with all it holds, so a form whose sections
	/// are all hidden gets a section of its own. A submit button without a name is named <see cref="CaptchaSubmitName"/>.
	/// </remarks>
	public Form WithCaptcha() {
		if (HasCaptcha())
			return this;
		var submit = Submit ?? new Submit();
		if (string.IsNullOrWhiteSpace(submit.Name))
			submit = submit with { Name = CaptchaSubmitName };
		var captcha = new CaptchaBlock { Submit = submit.Name };
		var sections = Sections ?? [];
		var last = Array.FindLastIndex(sections, section => section is { Display: not FormDisplayPolicy.Hidden });
		return this with {
			Submit = submit,
			Sections = last < 0
				? [.. sections, new FormSection { Children = [captcha] }]
				: sections.Select((section, index) => index == last ? section with { Children = [.. section.Children ?? [], captcha] } : section).ToArray()
		};
	}
}
