// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>
/// A form as its author writes it and as a store keeps it. It holds the sections with their controls, the data sources and the
/// shared validation rules the controls name, and how the form is submitted. It reads and writes itself as XML and as JSON, which
/// share one vocabulary, where an XML element is a JSON <c>type</c> in camel case and an XML attribute is a JSON property.
/// </summary>
/// <remarks>
/// A definition holds no values of a submission. <see cref="FormBinder"/> turns it into a bound form, which is a definition of
/// its own with the sources fetched, the repeaters expanded and the values filled in, ready for a renderer.
/// </remarks>
[XmlRoot("Form")]
[JsonObject(MemberSerialization.OptIn)]
public class FormDefinition {

	/// <summary>The name the form is stored and submitted under.</summary>
	[XmlAttribute("name")]
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string Name { get; set; }

	/// <summary>The version of the definition, which a submission records beside the name.</summary>
	[XmlAttribute("version")]
	[JsonProperty("version", NullValueHandling = NullValueHandling.Ignore)]
	public string Version { get; set; }

	/// <summary>The heading of the form.</summary>
	[XmlElement("Title")]
	[JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
	public string Title { get; set; }

	/// <summary>Text under the heading.</summary>
	[XmlElement("Description")]
	[JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
	public string Description { get; set; }

	/// <summary>A one-line template of a submission, such as <c>{FirstName} {LastName}</c>, whose tokens are field identifiers.</summary>
	[XmlElement("Summary")]
	[JsonProperty("summary", NullValueHandling = NullValueHandling.Ignore)]
	public string Summary { get; set; }

	/// <summary>The declared data sources that choice fields and repeaters name.</summary>
	[XmlElement("DataSource")]
	[JsonProperty("dataSources")]
	public FormDataSource[] DataSources { get; set => field = value ?? Array.Empty<FormDataSource>(); } = Array.Empty<FormDataSource>();

	/// <summary>The named validation rules that fields share through their <c>validation</c> attribute.</summary>
	[XmlElement("ValidationRules")]
	[JsonProperty("validationRules")]
	public FormValidationRules[] ValidationRules { get; set => field = value ?? Array.Empty<FormValidationRules>(); } = Array.Empty<FormValidationRules>();

	/// <summary>The sections of the form, in the order they are drawn.</summary>
	[XmlElement("Section")]
	[JsonProperty("sections")]
	public FormSection[] Sections { get; set => field = value ?? Array.Empty<FormSection>(); } = Array.Empty<FormSection>();

	/// <summary>How the form is submitted and what follows, or null for the renderer's defaults.</summary>
	[XmlElement("Submit")]
	[JsonProperty("submit", NullValueHandling = NullValueHandling.Ignore)]
	public FormSubmitOptions Submit { get; set; }

	/// <summary>Reads a definition from text in either syntax, telling XML from JSON by its first character.</summary>
	/// <param name="text">The definition as XML or JSON.</param>
	public static FormDefinition Read(string text) {
		Guard.ArgumentNotNullOrWhitespace(text, nameof(text));

		// An XML document starts with a tag, and its declaration has to be the first thing in the text.
		var trimmed = text.TrimStart();
		return trimmed.StartsWith('<') ? ReadXml(trimmed) : ReadJson(trimmed);
	}

	/// <summary>Reads a definition written as XML.</summary>
	/// <param name="xml">The XML text, whose root element is <c>Form</c>.</param>
	public static FormDefinition ReadXml(string xml) => Tools.Xml.ReadFromString<FormDefinition>(xml);

	/// <summary>Reads a definition written as JSON.</summary>
	/// <param name="json">The JSON text.</param>
	public static FormDefinition ReadJson(string json) => Tools.Json.ReadFromString<FormDefinition>(json);

	/// <summary>
	/// Reads a definition from the text an author typed, in either syntax, and names every problem with its place in that text. Text
	/// that cannot be read is a problem at the place its reader stopped, and never an exception.
	/// </summary>
	/// <remarks>
	/// A definition that was read has the problems of <see cref="GetProblems"/> as errors, each at the line of the control, the rule
	/// or the declaration it concerns. Whatever the text holds that is not read is a warning at its own line. In XML that is an
	/// element or an attribute the vocabulary does not know, an element written a second time, or text where none is read. In JSON it
	/// is a property the vocabulary does not know, a property written a second time, or text after the end of the definition. A
	/// document type declaration is refused.
	/// </remarks>
	/// <param name="text">The definition as XML or JSON, as it was typed.</param>
	/// <returns>The definition, or null when the text could not be read, and the problems in the order of the text.</returns>
	public static FormDefinitionInspection Inspect(string text) {
		Guard.ArgumentNotNull(text, nameof(text));

		// An XML declaration has to be the first thing its parser meets, so white space before one is passed over, as Read does, and
		// counted, so that every place is one in the text as it was typed. Any other text is read as it stands.
		var trimmed = text.TrimStart();
		var source = trimmed.StartsWith("<?xml", StringComparison.Ordinal) ? trimmed : text;
		var skipped = text.Substring(0, text.Length - source.Length);
		var skippedLines = skipped.Replace("\r\n", "\n").Count(character => character is '\n' or '\r');
		var skippedColumns = skipped.Length - skipped.LastIndexOfAny(['\n', '\r']) - 1;
		var problems = new List<FormDefinitionProblem>();
		FormDefinition definition = null;
		FormDefinitionMapBase map = null;

		// Read the text in its syntax. An XML definition is parsed once for its places, which refuses a document type declaration, and
		// read once by the serializer through a reader set up as the serializer sets up its own. Either may stop at a place its reader knows.
		if (trimmed.StartsWith('<')) {
			using var parser = XmlReader.Create(new StringReader(source), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, IgnoreWhitespace = true });
			using var reader = new XmlTextReader(new StringReader(source)) {
				WhitespaceHandling = WhitespaceHandling.Significant, Normalization = true, XmlResolver = null, DtdProcessing = DtdProcessing.Prohibit
			};
			XElement root = null;
			try {
				root = XDocument.Load(parser, LoadOptions.SetLineInfo).Root;
				definition = (FormDefinition)Tools.Xml.CachedSerializers[typeof(FormDefinition)].Deserialize(reader);
			} catch (XmlException error) {
				problems.Add(new FormDefinitionProblem { Message = $"The XML cannot be read. {error.Message}", Line = error.LineNumber, Column = error.LinePosition });
			} catch (InvalidOperationException error) {
				var cause = error.InnerMostException().Message;
				problems.Add(new FormDefinitionProblem { Message = $"The definition cannot be read. {cause}", Line = reader.LineNumber, Column = reader.LinePosition });
			}
			if (definition != null)
				map = new FormDefinitionXmlMap(definition, root);
		} else if (trimmed.Length > 0) {
			try {
				definition = ReadJson(source);
				if (definition != null)
					map = new FormDefinitionJsonMap(definition, source);
			} catch (JsonException error) {
				var (line, column) = error switch {
					JsonReaderException stopped => (stopped.LineNumber, stopped.LinePosition),
					JsonSerializationException stopped => (stopped.LineNumber, stopped.LinePosition),
					_ => (0, 0)
				};
				problems.Add(new FormDefinitionProblem { Message = $"The JSON cannot be read. {error.Message}", Line = line, Column = column });
			}
		}
		if (definition == null && problems.Count == 0)
			problems.Add(new FormDefinitionProblem { Message = "The text holds no definition" });

		// A definition that was read names its own problems, each at the element it concerns, and what the serializer passed over
		// is worth a warning, named after the control or the declaration it stands in.
		foreach (var problem in definition?.GetProblems() ?? []) {
			var (line, column) = map?.Locate(problem.Subject) ?? (0, 0);
			problems.Add(problem with { Line = line, Column = column });
		}
		foreach (var unread in map?.Unread ?? [])
			problems.Add(FormDefinitionProblem.About(null, unread.Message, unread.Owners) with { Severity = LogLevel.Warning, Line = unread.Line, Column = unread.Column });

		// The problems are listed in the order of the text as it was typed, and those without a place come last.
		return new FormDefinitionInspection(
			definition,
			problems
				.Select(problem => problem.Line == 0
					? problem
					: problem with { Line = problem.Line + skippedLines, Column = problem.Column + (problem.Line == 1 ? skippedColumns : 0) })
				.OrderBy(problem => problem.Line == 0)
				.ThenBy(problem => problem.Line)
				.ThenBy(problem => problem.Column)
				.ToArray()
		);
	}

	/// <summary>Writes the definition as XML.</summary>
	public string WriteXml() => Tools.Xml.WriteToString(this);

	/// <summary>Writes the definition as JSON.</summary>
	public string WriteJson() => Tools.Json.WriteToString(this);

	/// <summary>
	/// Returns the hash of the definition as <see cref="WriteJson"/> writes it, in lowercase hexadecimal. A page posts it with its values,
	/// so that the receiver knows which registered version of the form the visitor saw.
	/// </summary>
	public string GetHash() => Hashers.Hash(CHF.SHA2_256, Encoding.UTF8.GetBytes(WriteJson())).ToHexString(true);

	/// <summary>Whether <see cref="DataSources"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeDataSources() => DataSources.Length > 0;

	/// <summary>Whether <see cref="ValidationRules"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeValidationRules() => ValidationRules.Length > 0;

	/// <summary>Every control of the form, containers included, in the order a reader meets them.</summary>
	public IEnumerable<FormControl> GetAllControls() => Sections.Where(section => section != null).SelectMany(section => section.SelfAndDescendants());

	/// <summary>Every field of the form, in the order a reader meets them.</summary>
	public IEnumerable<FormField> GetAllFields() => GetAllControls().OfType<FormField>();

	/// <summary>
	/// Checks that the definition can be bound. The result names every problem an author can fix, such as a field without an
	/// identifier, an identifier used twice, a row with too many cells or a pattern rule without a message.
	/// </summary>
	/// <remarks>The messages are those of <see cref="GetProblems"/>, which also says which control each concerns.</remarks>
	public Result Validate() {
		// Every problem of the definition is a message of the result, in the order the problems were found.
		var result = Result.Default;
		foreach (var problem in GetProblems())
			result.Add(problem.Severity, problem.Message);
		return result;
	}

	/// <summary>
	/// Names everything an author has to fix before the definition can be bound, each with the control, the data source or the set
	/// of validation rules it concerns. <see cref="Inspect"/> gives the same problems with their lines in the text of a definition.
	/// </summary>
	/// <returns>The problems, each an error, or none for a definition that can be bound.</returns>
	public FormDefinitionProblem[] GetProblems() {
		// Collect the controls once, since every check reads them.
		var problems = new List<FormDefinitionProblem>();
		var controls = GetAllControls().Where(control => control != null).ToArray();
		var containers = controls.OfType<IFormContainer>().ToArray();
		if (Sections.Contains(null))
			problems.Add(FormDefinitionProblem.About(null, "A list of sections or fields holds an empty entry"));
		foreach (var container in containers.Where(container => container.Fields.Contains(null)))
			problems.Add(FormDefinitionProblem.About(container, "A list of sections or fields holds an empty entry"));

		// A field is stored under its identifier, so each needs one, and no two controls may share one. The second to use one is named.
		foreach (var field in controls.OfType<FormField>().Where(field => string.IsNullOrWhiteSpace(field.ID)))
			problems.Add(FormDefinitionProblem.About(field, $"The {field.GetType().Name} labelled '{field.Label}' has no id"));
		foreach (var duplicates in controls.Where(control => !string.IsNullOrWhiteSpace(control.ID)).GroupBy(control => control.ID).Where(group => group.Count() > 1))
			problems.Add(FormDefinitionProblem.About(duplicates.ElementAt(1), $"The id '{duplicates.Key}' is used by {duplicates.Count()} controls"));

		// A data source and a set of validation rules are found by name, so each needs one of its own.
		foreach (var declarations in new[] {
			DataSources.Select(source => (Declaration: (object)source, source?.Name)),
			ValidationRules.Select(rules => (Declaration: (object)rules, rules?.Name))
		}) {
			foreach (var unnamed in declarations.Where(declaration => string.IsNullOrWhiteSpace(declaration.Name)))
				problems.Add(FormDefinitionProblem.About(unnamed.Declaration, "A data source or a set of validation rules has no name"));
			foreach (var duplicates in declarations.Where(declaration => !string.IsNullOrWhiteSpace(declaration.Name)).GroupBy(declaration => declaration.Name)
				.Where(group => group.Count() > 1))
				problems.Add(FormDefinitionProblem.About(duplicates.ElementAt(1).Declaration, $"The name '{duplicates.Key}' is declared {duplicates.Count()} times"));
		}

		// A row holds a limited number of cells and no further row, and a cell exists only in a row.
		foreach (var row in controls.OfType<FormColumns>()) {
			if (row.Fields.Length > FormColumns.MaxCells)
				problems.Add(FormDefinitionProblem.About(row, $"A row of columns holds {row.Fields.Length} cells, and the most is {FormColumns.MaxCells}"));
			if (row.SelfAndDescendants().Skip(1).OfType<FormColumns>().FirstOrDefault() is { } inner)
				problems.Add(FormDefinitionProblem.About(inner, "A row of columns holds another row of columns, which is not supported"));
		}
		foreach (var column in containers.Where(container => container is not FormColumns).SelectMany(container => container.Fields.OfType<FormColumn>()))
			problems.Add(FormDefinitionProblem.About(column, "A column stands outside a row of columns"));

		// A repeater has to name the source whose rows it is repeated for.
		foreach (var repeater in controls.OfType<FormFieldRepeater>().Where(repeater => string.IsNullOrWhiteSpace(repeater.DataSource)))
			problems.Add(FormDefinitionProblem.About(repeater, $"The FieldRepeater '{repeater.ID}' names no data source"));

		// Each rule checks its own parameters, whether it is written in a field or in a shared set, and is named after what holds it.
		var rules = controls.OfType<FormField>().SelectMany(field => field.Rules.Select(rule => (Rule: rule, Owner: (object)field)))
			.Concat(ValidationRules.Where(set => set != null).SelectMany(set => set.Rules.Select(rule => (Rule: rule, Owner: (object)set))))
			.ToArray();
		foreach (var (rule, owner) in rules) {
			var mistake = rule == null ? "A list of rules holds an empty entry" : rule.GetDefinitionError();
			if (mistake != null)
				problems.Add(FormDefinitionProblem.About(rule, mistake, owner));
		}

		// A rule that compares with another field has to name a field of this form.
		var fieldIDs = controls.OfType<FormField>().Select(field => field.ID).ToHashSet();
		foreach (var (rule, owner) in rules.Where(item => item.Rule is FormEqualToRule compared && !fieldIDs.Contains(compared.Field)))
			problems.Add(FormDefinitionProblem.About(rule, $"An EqualTo rule names the field '{((FormEqualToRule)rule).Field}', which the form does not have", owner));
		return problems.ToArray();
	}
}
