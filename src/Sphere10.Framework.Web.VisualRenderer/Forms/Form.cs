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

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// A form as its author writes it: the sections with their fields and blocks, the data sources and the shared validation rules the
/// fields name, how the form is submitted, and the message shown once it is sent. In markup it is <c>&lt;Form&gt;</c>, the root of a
/// form or a block of a page. <see cref="FormMarkup"/> reads and writes it as XML and as JSON.
/// </summary>
/// <remarks>
/// A form holds no values of a submission, and it is plain data. Binding, checking and drawing it are done by
/// <c>Sphere10.Framework.Forms</c>, whose preparer turns it into the <see cref="FormView"/> the renderer draws.
/// </remarks>
[XmlRoot("Form")]
[JsonObject(MemberSerialization.OptIn)]
[JsonConverter(typeof(JsonSubTypeConverter))]
public sealed record Form : Block {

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
	public Section[] Sections { get; init; } = [];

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
	public IEnumerable<Block> GetAllBlocks() => Sections.Where(section => section != null).SelectMany(FormTree.SelfAndDescendants);

	/// <summary>Every field of the form, in the order a reader meets them.</summary>
	public IEnumerable<Field> GetAllFields() => GetAllBlocks().OfType<Field>();
}
