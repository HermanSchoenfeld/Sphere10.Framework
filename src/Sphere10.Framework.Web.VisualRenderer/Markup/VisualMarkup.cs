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
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Reads and writes the visual model as markup, in which each element is the model class of the same name and each plain property an attribute.
/// </summary>
/// <remarks>
/// <para>Markup has a page at its root (<see cref="Page"/>, <see cref="SectionedPage"/>, <see cref="ArticlesPage"/>, <see cref="LibraryPage"/> or
/// <see cref="GalleryPage"/>), or no root at all: blocks written one after another are read into a <see cref="Page"/> made for them.</para>
/// <para>Reading reports what it could not place, with its line and column: unknown elements and attributes, text where none belongs, bad values,
/// and what safe markup may not hold. Whitespace follows the rules of <see cref="VisualMarkupText"/>.</para>
/// </remarks>
public static class VisualMarkup {
	private const string ImplicitRootStart = "<" + nameof(Page) + ">";
	private const string ImplicitRootEnd = "</" + nameof(Page) + ">";
	private static readonly Regex DocumentPlace = new(@"\((\d+), (\d+)\)", RegexOptions.CultureInvariant);
	private static readonly Regex Declaration = new(@"^\s*<\?xml[^>]*\?>", RegexOptions.CultureInvariant);

	/// <summary>Reads markup.</summary>
	/// <param name="markup">The markup.</param>
	/// <param name="options">How to read it; <see cref="VisualMarkupOptions.Full"/> when null.</param>
	public static VisualMarkupResult Read(string markup, VisualMarkupOptions options = null) {
		ArgumentNullException.ThrowIfNull(markup);
		options ??= VisualMarkupOptions.Full;
		var problems = new List<VisualMarkupProblem>();

		// An XML declaration is blanked for the scan, which reads the markup as a fragment, so every place stays where it was.
		var declaration = Declaration.Match(markup);
		var declarationLength = declaration.Success ? declaration.Length : 0;
		var scanned = declaration.Success ? Blank(markup[..declarationLength]) + markup[declarationLength..] : markup;
		var scan = VisualMarkupScanner.Run(scanned, options, problems);
		if (!scan.CanDeserialize)
			return Result(null, false, problems);

		// Markup without a page at its root is content: it is read inside a Page that starts where the content starts.
		var isImplicit = !(scan.TopLevelElements == 1 && options.Vocabulary.IsPage(scan.RootName));
		var text = isImplicit ? markup[..declarationLength] + ImplicitRootStart + markup[declarationLength..] + ImplicitRootEnd : markup;
		var shift = isImplicit ? new PlaceShift(Place(markup, declarationLength), ImplicitRootStart.Length) : default;
		options.Vocabulary.TryGetType(isImplicit ? nameof(Page) : scan.RootName, out var rootType);
		var context = new ReadContext(options, shift, scan.Places, scan.Owners, problems);
		Node root;
		try {
			using var reader = new KeepSpacesReader(text);
			root = (Node)options.Vocabulary.GetSerializer(rootType).Deserialize(reader, context.Events);
		} catch (InvalidOperationException exception) {
			var (line, column) = ParsePlace(exception.Message);
			(line, column) = shift.Apply(line, column);
			problems.Add(new VisualMarkupProblem(VisualMarkupSeverity.Error, line, column, Explain(exception)));
			return Result(null, isImplicit, problems);
		}
		VisualMarkupText.Normalize(root);

		// A form the page holds was read by the form model, which found its own problems at their places in the markup that was read.
		var forms = EmbeddedFormsOf(root).ToArray();
		foreach (var form in forms)
			problems.AddRange(form.Problems.Select(problem => {
				var (line, column) = problem.Line > 0 ? shift.Apply(problem.Line, problem.Column) : (0, 0);
				return new VisualMarkupProblem(Enum.Parse<VisualMarkupSeverity>(problem.Severity.ToString()), line, column, problem.Message) { LeftOut = problem.LeftOut };
			}));

		// A form that could not be read leaves no page, as an element the serializer cannot read does, so the page is never drawn or written
		// back without it.
		return Result(forms.Any(form => form.Form == null) ? null : root, isImplicit, problems);
	}

	/// <summary>Writes a page as markup.</summary>
	/// <param name="page">The page.</param>
	/// <param name="vocabulary">The elements to write; <see cref="VisualMarkupVocabulary.Full"/> when null.</param>
	public static string Write(PageBase page, VisualMarkupVocabulary vocabulary = null) {
		ArgumentNullException.ThrowIfNull(page);
		var root = Serialize(page, vocabulary ?? VisualMarkupVocabulary.Full);
		return ToMarkup(root);
	}

	/// <summary>Writes blocks as markup with no root, as content that <see cref="Read"/> places in a <see cref="Page"/>.</summary>
	/// <param name="blocks">The blocks.</param>
	/// <param name="vocabulary">The elements to write; <see cref="VisualMarkupVocabulary.Full"/> when null.</param>
	public static string WriteContent(IEnumerable<Block> blocks, VisualMarkupVocabulary vocabulary = null) {
		ArgumentNullException.ThrowIfNull(blocks);
		vocabulary ??= VisualMarkupVocabulary.Full;
		var root = Serialize(new Page { Children = blocks.ToArray() }, vocabulary, depth: -1);
		return string.Join("\n", root.Elements().Select(ToMarkup));
	}

	private static XElement Serialize(PageBase page, VisualMarkupVocabulary vocabulary, int depth = 0) {
		if (!vocabulary.IsPage(VisualMarkupVocabulary.ElementNameOf(page.GetType())))
			throw new ArgumentException($"{page.GetType().Name} is not a page of the vocabulary.", nameof(page));
		var output = new StringBuilder();
		var settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
		using (var writer = XmlWriter.Create(output, settings)) {
			var namespaces = new XmlSerializerNamespaces();
			namespaces.Add(string.Empty, string.Empty);
			vocabulary.GetSerializer(page.GetType()).Serialize(writer, page, namespaces);
		}
		var root = XElement.Parse(output.ToString(), LoadOptions.PreserveWhitespace);
		if (depth < 0) {
			// Content with no root: each block is laid out as if it were at the top.
			foreach (var element in root.Elements())
				VisualMarkupFormatter.Format(element, vocabulary, 0);
		} else
			VisualMarkupFormatter.Format(root, vocabulary, depth);
		return root;
	}

	// Line breaks in text are written as they are, and in attributes as character references, so the markup reads the same on any system.
	private static string ToMarkup(XElement element) {
		var output = new StringBuilder();
		var settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace, ConformanceLevel = ConformanceLevel.Fragment };
		using (var writer = XmlWriter.Create(output, settings))
			element.WriteTo(writer);
		return output.ToString();
	}

	private static VisualMarkupResult Result(Node root, bool isImplicit, List<VisualMarkupProblem> problems)
		=> new() {
			Root = root,
			IsImplicit = isImplicit,
			Problems = problems.OrderBy(problem => problem.Line).ThenBy(problem => problem.Column).ToArray()
		};

	// The forms anywhere in a model just read.
	private static IEnumerable<EmbeddedForm> EmbeddedFormsOf(Node root) {
		var pending = new Stack<object>();
		pending.Push(root);
		while (pending.TryPop(out var current)) {
			if (current is EmbeddedForm form) {
				yield return form;
				continue;
			}
			if (current == null || !VisualMarkupVocabulary.IsModelType(current.GetType()))
				continue;
			foreach (var property in current.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.GetIndexParameters().Length == 0)) {
				switch (property.GetValue(current)) {
					case Node node:
						pending.Push(node);
						break;
					case Array items when items.GetType().GetElementType() is { IsPrimitive: false } element && element != typeof(string):
						foreach (var item in items)
							pending.Push(item);
						break;
				}
			}
		}
	}

	private static string Explain(InvalidOperationException exception) {
		// The serializer says where in its outer message and what in its inner one.
		var inner = exception.InnerException;
		while (inner?.InnerException != null && inner is not XmlException)
			inner = inner.InnerException;
		return inner == null ? exception.Message : VisualMarkupScanner.StripPlace(inner.Message);
	}

	private static (int Line, int Column) ParsePlace(string message) {
		var match = DocumentPlace.Match(message);
		return match.Success ? (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value)) : (0, 0);
	}

	private static (int Line, int Column) Place(string text, int index) {
		var line = 1;
		var lineStart = 0;
		for (var position = 0; position < index; position++)
			if (text[position] == '\n') {
				line++;
				lineStart = position + 1;
			}
		return (line, index - lineStart + 1);
	}

	private static string Blank(string text) => new(text.Select(character => character is '\n' or '\r' ? character : ' ').ToArray());

	/// <summary>Moves the places of the read markup back to the author's markup, where an implicit root was inserted.</summary>
	/// <param name="At">The line and column at which the root was inserted.</param>
	/// <param name="Length">How many characters were inserted.</param>
	private readonly record struct PlaceShift((int Line, int Column) At, int Length) {

		public (int Line, int Column) Apply(int line, int column)
			=> Length > 0 && line == At.Line && column > At.Column ? (line, Math.Max(At.Column, column - Length)) : (line, column);
	}

	/// <summary>The state of one read: its options, its place shift and the problems found.</summary>
	private sealed class ReadContext {
		private readonly VisualMarkupOptions _options;
		private readonly PlaceShift _shift;
		private readonly IReadOnlyDictionary<(int Line, int Column), (int Line, int Column)> _places;
		private readonly IReadOnlyDictionary<(int Line, int Column), string> _owners;
		private readonly List<VisualMarkupProblem> _problems;

		public ReadContext(
			VisualMarkupOptions options,
			PlaceShift shift,
			IReadOnlyDictionary<(int Line, int Column), (int Line, int Column)> places,
			IReadOnlyDictionary<(int Line, int Column), string> owners,
			List<VisualMarkupProblem> problems
		) {
			_options = options;
			_shift = shift;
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
			var name = args.Element.LocalName;
			var place = Locate(args.LineNumber, args.LinePosition, true);
			var refused = !_options.Vocabulary.TryGetType(name, out _) && _options.Vocabulary.IsSafe && VisualMarkupVocabulary.Full.TryGetType(name, out _);
			var message = refused ? $"<{name}> is not allowed in safe markup." : $"<{name}> is not allowed in <{OwnerAt(place, args.ObjectBeingDeserialized)}>.";
			_problems.Add(new VisualMarkupProblem(VisualMarkupSeverity.Error, place.Line, place.Column, message + " It is left out.") { LeftOut = !refused });
		}

		private void OnUnknownAttribute(XmlAttributeEventArgs args) {
			if (args.Attr.NamespaceURI.Length > 0)
				return;
			var place = Locate(args.LineNumber, args.LinePosition, true);
			_problems.Add(new VisualMarkupProblem(VisualMarkupSeverity.Error, place.Line, place.Column,
				$"<{OwnerAt(place, args.ObjectBeingDeserialized)}> has no attribute {args.Attr.LocalName}. It is left out.") { LeftOut = true });
		}

		private void OnUnknownNode(XmlNodeEventArgs args) {
			// Whitespace between blocks is layout. Other text has no place in an element that holds no text.
			if (args.NodeType is not (XmlNodeType.Text or XmlNodeType.CDATA) || string.IsNullOrWhiteSpace(args.Text))
				return;
			var place = Locate(args.LineNumber, args.LinePosition, false);
			_problems.Add(new VisualMarkupProblem(VisualMarkupSeverity.Warning, place.Line, place.Column,
				$"<{OwnerAt(place, args.ObjectBeingDeserialized)}> holds no text, so \"{Shorten(args.Text.Trim())}\" is left out.") { LeftOut = true });
		}

		// The place in the author's markup, at the name of an element or attribute when the serializer reports the node after it.
		private (int Line, int Column) Locate(int line, int column, bool atName) {
			var place = _shift.Apply(line, column);
			return atName && _places.TryGetValue(place, out var name) ? name : place;
		}

		// The element that holds what is at a place, by the name the author wrote, or by the class being read when the scan has none.
		private string OwnerAt((int Line, int Column) place, object node)
			=> _owners.TryGetValue(place, out var owner) ? owner : node == null ? "markup" : VisualMarkupVocabulary.ElementNameOf(node.GetType());

		private static string Shorten(string text) => text.Length <= 40 ? text : text[..37] + "...";
	}
}
