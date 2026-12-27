// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using System.Xml.Serialization;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Lays out what the serializer wrote so that a person can read it and <see cref="VisualMarkup.Read"/> reads back the same model.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Structural elements put each child on its own indented line.</item>
/// <item>Elements that hold text get no layout inside, because whitespace there is text, except that a text block's own blocks follow its text,
/// each on its own line. The serializer writes the blocks first, because <see cref="Container.Children"/> is declared before the text.</item>
/// <item>A line break in text becomes <see cref="Break"/>; in a label that cannot hold one, a space.</item>
/// </list>
/// </remarks>
internal static class VisualMarkupFormatter {
	private const string Indentation = "  ";

	/// <summary>Lays out an element and everything inside it.</summary>
	/// <param name="element">The element.</param>
	/// <param name="vocabulary">The vocabulary it was written with.</param>
	/// <param name="depth">How deep the element is.</param>
	public static void Format(XElement element, VisualMarkupVocabulary vocabulary, int depth) {
		var type = vocabulary.FindElementType(element.Name.LocalName);
		if (type != null && VisualMarkupText.IsVerbatim(type))
			return;
		if (type == typeof(EmbeddedForm)) {
			// The form model lays out its own markup from the left margin; here it moves in to the form's depth.
			foreach (var layout in element.DescendantNodes().OfType<XText>().Where(text => text.Value.Contains('\n') && string.IsNullOrWhiteSpace(text.Value)).ToArray())
				layout.Value = layout.Value.Replace("\n", NewLine(depth));
			return;
		}
		if (IsTextHolder(element, type, vocabulary)) {
			FormatText(element, type, vocabulary, depth);
			return;
		}

		// An element's own parts, such as a toggle's summary or a database's properties, come before the blocks or records it holds.
		var children = element.Elements().OrderBy(child => vocabulary.TryGetType(child.Name.LocalName, out _) ? 1 : 0).ToArray();
		foreach (var child in children) {
			child.Remove();
			element.Add(new XText(NewLine(depth + 1)), child);
			Format(child, vocabulary, depth + 1);
		}
		if (children.Length > 0)
			element.Add(new XText(NewLine(depth)));
	}

	private static void FormatText(XElement element, Type type, VisualMarkupVocabulary vocabulary, int depth) {
		var holdsInlines = type == null || HasContent(type);
		foreach (var text in element.Nodes().OfType<XText>().ToArray()) {
			var value = text.Value.Replace("\r\n", "\n").Replace('\r', '\n');
			if (!value.Contains('\n'))
				continue;
			if (!holdsInlines) {
				text.Value = value.Replace('\n', ' ');
				continue;
			}
			var parts = value.Split('\n');
			text.AddBeforeSelf(parts.SelectMany((part, index) => index == 0 ? [new XText(part)] : new XNode[] { new XElement(nameof(Break)), new XText(part) }).Where(node => node is not XText { Value.Length: 0 }));
			text.Remove();
		}

		// A text block's blocks follow its text, each on its own line; reading drops whitespace with a line break at the end of the text.
		var blocks = typeof(TextBlock).IsAssignableFrom(type)
			? element.Elements().Where(child => !typeof(Inline).IsAssignableFrom(vocabulary.FindElementType(child.Name.LocalName) ?? typeof(object))).ToArray()
			: [];
		foreach (var inline in element.Elements().Except(blocks).ToArray())
			Format(inline, vocabulary, depth + 1);
		foreach (var block in blocks) {
			block.Remove();
			element.Add(new XText(NewLine(depth + 1)), block);
			Format(block, vocabulary, depth + 1);
		}
		if (blocks.Length > 0)
			element.Add(new XText(NewLine(depth)));
	}

	private static bool IsTextHolder(XElement element, Type type, VisualMarkupVocabulary vocabulary) {
		if (type != null)
			return HasContent(type) || HasText(type) || typeof(Inline).IsAssignableFrom(type);
		// An element named after its property, such as a caption, holds text when it holds text or inline elements.
		return element.Nodes().OfType<XText>().Any() || element.Elements().Any(child => typeof(Inline).IsAssignableFrom(vocabulary.FindElementType(child.Name.LocalName) ?? typeof(object)));
	}

	private static bool HasContent(Type type) => type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Any(property => property.PropertyType == typeof(object[]));

	private static bool HasText(Type type) => type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Any(property => property.IsDefined(typeof(XmlTextAttribute)));

	private static string NewLine(int depth) => "\n" + string.Concat(Enumerable.Repeat(Indentation, depth));
}
