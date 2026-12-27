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
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// Reads and writes a <see cref="Form"/> as markup or as JSON. Markup has one <c>&lt;Form&gt;</c> at its root, in which each element is the
/// model class of its name and each plain property an attribute; JSON names each block by its <c>type</c>. Both read every shape forms were
/// written in before and turn the old shapes into the current ones, so a form written now holds only current elements.
/// </summary>
/// <remarks>
/// <para>Reading markup reports what it could not place, with its line and column: unknown elements and attributes, text where none belongs,
/// bad values, and what safe markup may not hold. The elements are the form model's alone, so a form read here holds nothing a renderer cannot
/// draw. Whitespace follows the rules of the Visual Renderer's markup, so text reads the same in a form and in a page.</para>
/// </remarks>
public static class FormMarkup {
	private static readonly Regex DocumentPlace = new(@"\((\d+), (\d+)\)", RegexOptions.CultureInvariant);
	private static readonly Regex Declaration = new(@"^\s*<\?xml[^>]*\?>", RegexOptions.CultureInvariant);

	/// <summary>Reads a form in either syntax, telling markup from JSON by its first character.</summary>
	/// <param name="text">The form as markup or JSON.</param>
	/// <param name="options">How to read markup; <see cref="FormMarkupOptions.Full"/> when null.</param>
	/// <exception cref="FormatException">The text holds no form that can be read.</exception>
	public static Form Read(string text, FormMarkupOptions options = null) {
		Guard.ArgumentNotNullOrWhitespace(text, nameof(text));
		var trimmed = text.TrimStart();
		if (!trimmed.StartsWith('<'))
			return ReadJson(trimmed);
		var result = ReadXml(trimmed, options);
		return result.Form ?? throw new FormatException(
			"The markup holds no form. " + string.Join(" ", result.Problems.Where(problem => problem.Severity == FormMarkupSeverity.Error).Select(problem => problem.ToString()))
		);
	}

	/// <summary>Reads a form written as markup, naming every problem with its place.</summary>
	/// <param name="markup">The markup, whose root is <c>&lt;Form&gt;</c>.</param>
	/// <param name="options">How to read it; <see cref="FormMarkupOptions.Full"/> when null.</param>
	/// <param name="upgrade">Whether old shapes are turned into current ones, as <see cref="Upgrade"/> does. False keeps the form as it was written.</param>
	/// <returns>The read, whose form is null when the markup holds no form.</returns>
	public static FormMarkupResult ReadXml(string markup, FormMarkupOptions options = null, bool upgrade = true) {
		ArgumentNullException.ThrowIfNull(markup);
		options ??= FormMarkupOptions.Full;
		var problems = new List<FormMarkupProblem>();

		// An XML declaration is blanked for the scan, which reads the markup as a fragment, so every place stays where it was.
		var declaration = Declaration.Match(markup);
		var scanned = declaration.Success ? Blank(markup[..declaration.Length]) + markup[declaration.Length..] : markup;
		var scan = FormMarkupScanner.Run(scanned, options, problems);
		if (!scan.CanDeserialize)
			return Result(null, problems);
		if (scan.TopLevelElements != 1 || scan.RootName != FormMarkupVocabulary.ElementNameOf(typeof(Form))) {
			problems.Add(new FormMarkupProblem(FormMarkupSeverity.Error, 1, 1, "The markup holds no form: its root has to be one <Form>."));
			return Result(null, problems);
		}

		var context = new ReadContext(scan.Places, scan.Owners, problems);
		Form form;
		try {
			using var reader = new FormKeepSpacesReader(new StringReader(markup));
			form = (Form)FormMarkupVocabulary.Instance.Serializer.Deserialize(reader, context.Events);
		} catch (InvalidOperationException exception) {
			var (line, column) = ParsePlace(exception.Message);
			problems.Add(new FormMarkupProblem(FormMarkupSeverity.Error, line, column, Explain(exception)));
			return Result(null, problems);
		}
		FormMarkupText.Normalize(form);
		form = Unwrap(form);
		return Result(upgrade ? Upgrade(form) : form, problems);
	}

	/// <summary>Reads a form written as JSON.</summary>
	/// <param name="json">The JSON text.</param>
	/// <param name="upgrade">Whether old shapes are turned into current ones, as <see cref="Upgrade"/> does. False keeps the form as it was written.</param>
	public static Form ReadJson(string json, bool upgrade = true) {
		Guard.ArgumentNotNullOrWhitespace(json, nameof(json));
		var form = Tools.Json.ReadFromString<Form>(json);
		return form == null || !upgrade ? form : Upgrade(form);
	}

	/// <summary>Writes a form as markup, laid out so that a person can read it.</summary>
	/// <param name="form">The form.</param>
	public static string WriteXml(Form form) {
		ArgumentNullException.ThrowIfNull(form);
		var vocabulary = FormMarkupVocabulary.Instance;
		var output = new StringBuilder();
		var settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
		using (var writer = XmlWriter.Create(output, settings)) {
			var namespaces = new XmlSerializerNamespaces();
			namespaces.Add(string.Empty, string.Empty);
			vocabulary.Serializer.Serialize(writer, form, namespaces);
		}
		var root = XElement.Parse(output.ToString(), LoadOptions.PreserveWhitespace);
		FormMarkupFormatter.Format(root, vocabulary, 0);

		// Line breaks in text are written as they are, and in attributes as character references, so the markup reads the same on any system.
		var markup = new StringBuilder();
		var layout = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace, ConformanceLevel = ConformanceLevel.Fragment };
		using (var writer = XmlWriter.Create(markup, layout))
			root.WriteTo(writer);
		return markup.ToString();
	}

	/// <summary>Writes a form as indented JSON.</summary>
	/// <param name="form">The form.</param>
	public static string WriteJson(Form form) {
		ArgumentNullException.ThrowIfNull(form);
		return Tools.Json.WriteToString(form);
	}

	/// <summary>
	/// The elements that stand only inside a <c>&lt;Form&gt;</c>: its fields, its repeaters, its captcha and the old shapes of its text and
	/// links. Page markup refuses them outside a form.
	/// </summary>
	public static IReadOnlySet<string> FormOnlyElements => FormMarkupVocabulary.FormOnlyElements;

	/// <summary>The name of the element of a form model class in markup, such as <c>Captcha</c> for <see cref="CaptchaBlock"/>.</summary>
	/// <param name="type">The class.</param>
	public static string ElementNameOf(Type type) => FormMarkupVocabulary.ElementNameOf(type);

	/// <summary>
	/// Turns the old shapes of a form into current ones: a <see cref="Label"/> becomes a <see cref="FormParagraph"/>, an <see cref="HtmlBox"/>
	/// a paragraph holding a <see cref="FormLink"/>. One that was hidden is left out, and one shown only with a value is put in an untitled
	/// section that is shown only with a value.
	/// </summary>
	/// <param name="form">The form as it was read.</param>
	public static Form Upgrade(Form form) {
		ArgumentNullException.ThrowIfNull(form);
		return FormTree.Rewrite(form, UpgradeBlock);
	}

	// Adds the blocks that old shapes wrote inside a wrapper element to the blocks of their container, after those written directly in it.
	private static Form Unwrap(Form form)
		=> form with { Sections = (form.Sections ?? []).Select(section => section == null ? null : (FormSection)Unwrap((FormBlock)section)).ToArray() };

	private static FormBlock Unwrap(FormBlock block) {
		if (block is not FormContainer container)
			return block;
		var children = (container.Children ?? []).Concat(container.WrappedChildren ?? []).Select(child => child == null ? null : Unwrap(child)).ToArray();
		return container with { Children = children, WrappedChildren = null };
	}

	private static IEnumerable<FormBlock> UpgradeBlock(FormBlock block) {
		var (paragraph, display) = block switch {
			Label label => (new FormParagraph { Id = label.Id, Content = string.IsNullOrEmpty(label.Text) ? [] : [label.Text] }, label.Display),
			HtmlBox link => (new FormParagraph { Id = link.Id, Content = LinkContent(link) }, link.Display),
			_ => (null, FormDisplayPolicy.Always)
		};
		if (paragraph == null)
			return [block];
		return display switch {
			FormDisplayPolicy.Hidden => [],
			FormDisplayPolicy.HiddenWhenEmpty => [new FormSection { Display = FormDisplayPolicy.HiddenWhenEmpty, Children = [paragraph] }],
			_ => [paragraph]
		};
	}

	private static object[] LinkContent(HtmlBox link) {
		var text = string.IsNullOrEmpty(link.Text) ? link.Url ?? string.Empty : link.Text;
		if (string.IsNullOrEmpty(link.Url))
			return text.Length == 0 ? [] : [text];
		return [new FormLink { Url = link.Url, Content = [text] }];
	}

	private static FormMarkupResult Result(Form form, List<FormMarkupProblem> problems)
		=> new() { Form = form, Problems = problems.OrderBy(problem => problem.Line).ThenBy(problem => problem.Column).ToArray() };

	private static string Blank(string text) => new(text.Select(character => character is '\n' or '\r' ? character : ' ').ToArray());

	private static string Explain(InvalidOperationException exception) {
		// The serializer says where in its outer message and what in its inner one.
		var inner = exception.InnerException;
		while (inner?.InnerException != null && inner is not XmlException)
			inner = inner.InnerException;
		return inner == null ? exception.Message : FormMarkupScanner.StripPlace(inner.Message);
	}

	private static (int Line, int Column) ParsePlace(string message) {
		var match = DocumentPlace.Match(message);
		return match.Success ? (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value)) : (0, 0);
	}

	/// <summary>The state of one read: the places the scan found and the problems found.</summary>
	private sealed class ReadContext {
		private readonly IReadOnlyDictionary<(int Line, int Column), (int Line, int Column)> _places;
		private readonly IReadOnlyDictionary<(int Line, int Column), string> _owners;
		private readonly List<FormMarkupProblem> _problems;

		public ReadContext(
			IReadOnlyDictionary<(int Line, int Column), (int Line, int Column)> places,
			IReadOnlyDictionary<(int Line, int Column), string> owners,
			List<FormMarkupProblem> problems
		) {
			_places = places;
			_owners = owners;
			_problems = problems;
			Events = new XmlDeserializationEvents {
				OnUnknownElement = (_, args) => OnUnknownElement(args),
				OnUnknownAttribute = (_, args) => OnUnknownAttribute(args),
				OnUnknownNode = (_, args) => OnUnknownNode(args)
			};
		}

		public XmlDeserializationEvents Events { get; }

		private void OnUnknownElement(XmlElementEventArgs args) {
			var place = Locate(args.LineNumber, args.LinePosition, true);
			_problems.Add(new FormMarkupProblem(FormMarkupSeverity.Error, place.Line, place.Column,
				$"<{args.Element.LocalName}> is not allowed in <{OwnerAt(place, args.ObjectBeingDeserialized)}>. It is left out.") { LeftOut = true });
		}

		private void OnUnknownAttribute(XmlAttributeEventArgs args) {
			if (args.Attr.NamespaceURI.Length > 0)
				return;
			var place = Locate(args.LineNumber, args.LinePosition, true);
			_problems.Add(new FormMarkupProblem(FormMarkupSeverity.Error, place.Line, place.Column,
				$"<{OwnerAt(place, args.ObjectBeingDeserialized)}> has no attribute {args.Attr.LocalName}. It is left out.") { LeftOut = true });
		}

		private void OnUnknownNode(XmlNodeEventArgs args) {
			// Whitespace between blocks is layout. Other text has no place in an element that holds no text.
			if (args.NodeType is not (XmlNodeType.Text or XmlNodeType.CDATA) || string.IsNullOrWhiteSpace(args.Text))
				return;
			var place = Locate(args.LineNumber, args.LinePosition, false);
			_problems.Add(new FormMarkupProblem(FormMarkupSeverity.Warning, place.Line, place.Column,
				$"<{OwnerAt(place, args.ObjectBeingDeserialized)}> holds no text, so \"{Shorten(args.Text.Trim())}\" is left out.") { LeftOut = true });
		}

		// The place in the author's markup, at the name of an element or attribute when the serializer reports the node after it.
		private (int Line, int Column) Locate(int line, int column, bool atName)
			=> atName && _places.TryGetValue((line, column), out var name) ? name : (line, column);

		// The element that holds what is at a place, by the name the author wrote, or by the class being read when the scan has none.
		private string OwnerAt((int Line, int Column) place, object node)
			=> _owners.TryGetValue(place, out var owner) ? owner : node == null ? "markup" : FormMarkupVocabulary.ElementNameOf(node.GetType());

		private static string Shorten(string text) => text.Length <= 40 ? text : text[..37] + "...";
	}
}
