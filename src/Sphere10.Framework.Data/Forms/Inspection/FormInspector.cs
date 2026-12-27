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
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Newtonsoft.Json;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;
using Section = Sphere10.Framework.Web.VisualRenderer.Forms.Section;

namespace Sphere10.Framework.Forms;

/// <summary>
/// Reads a form from the text an author typed, in markup or JSON, and names every problem with its place in that text. Text that cannot be
/// read is a problem at the place its reader stopped, and never an exception.
/// </summary>
/// <remarks>
/// A form that was read has the problems of <see cref="FormChecker.GetProblems"/> as errors, each at the line of the block, the rule or the
/// declaration it concerns. What the text holds that the form does not know is a warning at its place, and the form is read without it:
/// in markup an unknown element or attribute or text where none belongs, which the markup reader leaves out, and in JSON an unknown
/// property, a property written a second time or text after the end of the form. Forms have always been read so, and one written before
/// is still used as it was. Markup that cannot be read, a value of the wrong kind and an element the safe vocabulary refuses are errors.
/// A document type declaration is refused.
/// </remarks>
public static class FormInspector {

	/// <summary>Reads a form and names its problems.</summary>
	/// <param name="text">The form as markup or JSON, as it was typed.</param>
	/// <param name="options">How to read markup; <see cref="VisualMarkupOptions.Full"/> when null.</param>
	/// <returns>The form with its old shapes turned into current ones, or null when the text could not be read, and the problems in the order of the text.</returns>
	public static FormInspection Inspect(string text, VisualMarkupOptions options = null) {
		Guard.ArgumentNotNull(text, nameof(text));
		options ??= VisualMarkupOptions.Full;
		var problems = new List<FormProblem>();
		Form form = null;
		FormMapBase map = null;
		var trimmed = text.TrimStart();
		if (trimmed.StartsWith('<')) {
			// The markup reader places its own problems in the text as it was typed.
			// An XML declaration after white space is blanked, so that the reader accepts it and every place stays where it was typed.
			text = BlankDeclaration(text);
			var read = FormMarkup.ReadXml(text, options, upgrade: false);
			form = read.Root as Form;
			if (form != null && TryParse(text) is { } root)
				map = new FormXmlMap(form, root, options.Vocabulary);
			problems.AddRange(read.Problems.Select(problem => FormProblem.About(null, problem.Message, map?.OwnersAt((problem.Line, problem.Column)) ?? []) with {
				Severity = problem.Severity == VisualMarkupSeverity.Error && !problem.LeftOut ? LogLevel.Error : LogLevel.Warning,
				Line = problem.Line,
				Column = problem.Column
			}));
		} else if (trimmed.Length > 0) {
			// White space before the JSON is part of the text, so the places are those of the text as it was typed.
			try {
				form = FormMarkup.ReadJson(text, upgrade: false);
				if (form != null)
					map = new FormJsonMap(form, text);
			} catch (JsonException error) {
				var (line, column) = error switch {
					JsonReaderException stopped => (stopped.LineNumber, stopped.LinePosition),
					JsonSerializationException stopped => (stopped.LineNumber, stopped.LinePosition),
					_ => (0, 0)
				};
				problems.Add(new FormProblem { Message = $"The JSON cannot be read. {error.Message}", Line = line, Column = column });
			}
		}
		if (form == null && problems.All(problem => problem.Severity != LogLevel.Error))
			problems.Add(new FormProblem { Message = "The text holds no form" });

		// A form that was read names its own problems, each at the block it concerns, and what the JSON reader passed over is worth a warning.
		foreach (var problem in form == null ? [] : FormChecker.GetProblems(form)) {
			var (line, column) = map?.Locate(problem.Subject) ?? (0, 0);
			problems.Add(problem with { Line = line, Column = column });
		}
		foreach (var unread in map?.Unread ?? [])
			problems.Add(FormProblem.About(null, unread.Message, unread.Owners) with { Severity = LogLevel.Warning, Line = unread.Line, Column = unread.Column });

		// The problems are listed in the order of the text, and those without a place come last.
		return new FormInspection(
			form == null ? null : FormMarkup.Upgrade(form),
			problems
				.OrderBy(problem => problem.Line == 0)
				.ThenBy(problem => problem.Line)
				.ThenBy(problem => problem.Column)
				.ToArray()
		);
	}

	// The form's element with its places in the text as it was typed, or null when the markup cannot be parsed. An XML declaration is blanked,
	// as the markup reader blanks it, so that white space before it is allowed and every place stays where it was.
	private static XElement TryParse(string text) {
		try {
			var scanned = BlankDeclaration(text);
			var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, ConformanceLevel = ConformanceLevel.Fragment };
			using var reader = XmlReader.Create(new StringReader(scanned), settings);
			reader.MoveToContent();
			return reader.NodeType == XmlNodeType.Element ? XElement.Load(reader, LoadOptions.SetLineInfo) : null;
		} catch (XmlException) {
			return null;
		}
	}

	// The text with a leading XML declaration turned into spaces, keeping its line breaks.
	private static string BlankDeclaration(string text) {
		var declaration = Regex.Match(text, @"^\s*<\?xml[^>]*\?>", RegexOptions.CultureInvariant);
		return declaration.Success
			? new string(text[..declaration.Length].Select(character => character is '\n' or '\r' ? character : ' ').ToArray()) + text[declaration.Length..]
			: text;
	}
}