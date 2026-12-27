// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.Serialization;
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// A form that a page holds, the element <c>&lt;Form&gt;</c> of page markup. The form is the data model of
/// <see cref="Sphere10.Framework.Data.Forms"/>, read and written by <see cref="FormMarkup"/>, and <see cref="FormPreparer"/> replaces the block
/// with the form's <see cref="FormView"/> when <see cref="VisualPagePreparer"/> prepares the page.
/// </summary>
/// <remarks>
/// <see cref="VisualMarkup.Read"/> reports the problems of the form with those of the page, each at its place in the page, and reads no page
/// when the form cannot be read. Read by an <see cref="XmlSerializer"/> of its own, the form is read from the markup the reader gives back,
/// and its problems are placed from the line on which its element starts.
/// </remarks>
[XmlRoot("Form")]
public sealed record EmbeddedForm : Block, IXmlSerializable {
	private Form _form;
	private FormMarkupProblem[] _problems = [];

	/// <summary>The form.</summary>
	[XmlIgnore]
	public Form Form { get => _form; init => _form = value; }

	/// <summary>The problems reading the form found, placed in the page's markup.</summary>
	[XmlIgnore]
	public IReadOnlyList<FormMarkupProblem> Problems { get => _problems; init => _problems = value?.ToArray() ?? []; }

	/// <inheritdoc />
	XmlSchema IXmlSerializable.GetSchema() => null;

	/// <inheritdoc />
	void IXmlSerializable.ReadXml(XmlReader reader) {
		var result = reader is KeepSpacesReader { Text: not null } page && page.HasLineInfo() ? ReadInPage(page) : ReadAlone(reader);
		_form = result.Form;
		_problems = result.Problems.ToArray();
	}

	/// <inheritdoc />
	void IXmlSerializable.WriteXml(XmlWriter writer) {
		// The serializer writes the element itself; the form writes its attributes and what it holds.
		if (_form == null)
			throw new InvalidOperationException("The <Form> holds no form, so there is nothing to write. A form that could not be read leaves no page.");
		var element = XElement.Parse(FormMarkup.WriteXml(_form), LoadOptions.PreserveWhitespace);
		foreach (var attribute in element.Attributes())
			writer.WriteAttributeString(attribute.Name.LocalName, attribute.Value);
		foreach (var node in element.Nodes())
			node.WriteTo(writer);
	}

	// The form as the page's author wrote it: the page's text with all but the form's element blanked, so every place is a place in the page.
	private static FormMarkupResult ReadInPage(KeepSpacesReader reader) {
		var text = reader.Text;
		var start = OffsetOf(text, 0, reader.LineNumber, reader.LinePosition) - 1;
		var end = EndOfElement(text, start);
		reader.Skip();
		return FormMarkup.ReadXml(Blank(text[..start]) + text[start..end] + Blank(text[end..]));
	}

	// The form as the reader gives it back, with its problems moved from its own first line to where its element starts.
	private static FormMarkupResult ReadAlone(XmlReader reader) {
		var (line, column) = reader is IXmlLineInfo place && place.HasLineInfo() ? (place.LineNumber, place.LinePosition - 1) : (1, 1);
		var result = FormMarkup.ReadXml(reader.ReadOuterXml());
		return result with {
			Problems = result.Problems
				.Select(problem => problem.Line <= 0 ? problem : problem with {
					Line = line + problem.Line - 1,
					Column = problem.Line == 1 ? column + problem.Column - 1 : problem.Column
				})
				.ToArray()
		};
	}

	// The index just past the element whose start tag begins at the index given, which the page's scan found well formed.
	private static int EndOfElement(string text, int start) {
		var settings = new XmlReaderSettings { ConformanceLevel = ConformanceLevel.Fragment, DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
		using var reader = XmlReader.Create(new StringReader(text[start..]), settings);
		reader.MoveToContent();
		if (reader.IsEmptyElement)
			return EndOfStartTag(text, start);
		var depth = reader.Depth;
		while (reader.Read())
			if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth) {
				var place = (IXmlLineInfo)reader;
				return text.IndexOf('>', OffsetOf(text, start, place.LineNumber, place.LinePosition)) + 1;
			}
		return text.Length;
	}

	// The index just past the start tag that begins at the index given, a '>' inside a quoted value being part of the value.
	private static int EndOfStartTag(string text, int start) {
		var quote = '\0';
		for (var index = start; index < text.Length; index++) {
			var character = text[index];
			if (quote != '\0') {
				if (character == quote)
					quote = '\0';
			} else if (character is '"' or '\'')
				quote = character;
			else if (character == '>')
				return index + 1;
		}
		return text.Length;
	}

	// The index of a line and column counted from an index of the text, line breaks counted as an XML reader counts them.
	private static int OffsetOf(string text, int from, int line, int column) {
		var index = from;
		for (var current = 1; current < line && index < text.Length; index++)
			if (text[index] == '\n' || text[index] == '\r' && (index + 1 >= text.Length || text[index + 1] != '\n'))
				current++;
		return Math.Min(text.Length, index + column - 1);
	}

	private static string Blank(string text) => new(text.Select(character => character is '\n' or '\r' ? character : ' ').ToArray());
}
