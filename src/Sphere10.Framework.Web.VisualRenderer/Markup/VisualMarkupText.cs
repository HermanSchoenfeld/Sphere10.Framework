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
using System.Text;
using System.Xml.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Gives the text of read markup the meaning its author sees, while keeping every space that a writer puts there.
/// </summary>
/// <remarks>
/// <para>Whitespace that holds a line break is layout: at the start or the end of a text it is dropped from the first line break on, and inside a
/// text it becomes one space, as in HTML. Whitespace on one line is kept as written, so <c>a  b</c> keeps both spaces and the space between two
/// inline elements stays.</para>
/// <para>Code, HTML and equations keep their text, except that text which starts on the line after its element loses that first line break, a last
/// line of whitespace and the indentation that all its lines share.</para>
/// <para>A line break inside text is the <see cref="Break"/> element, which <see cref="VisualMarkup.Write"/> writes for a line break in the model.</para>
/// </remarks>
internal static class VisualMarkupText {
	private static readonly HashSet<Type> VerbatimTypes = [typeof(CodeBlock), typeof(Html), typeof(EquationBlock), typeof(Equation)];
	private static readonly SynchronizedDictionary<Type, TypeProperties> PropertiesByType = new();

	/// <summary>Whether the text of this class is kept as written.</summary>
	/// <param name="type">The class.</param>
	public static bool IsVerbatim(Type type) => VerbatimTypes.Contains(type);

	/// <summary>
	/// Gives the text of a model just read from markup its meaning, and its empty lists their empty arrays. The model is changed in place, so it
	/// must not be shared yet.
	/// </summary>
	/// <param name="root">The model.</param>
	public static void Normalize(object root) => Normalize(root, new HashSet<object>(ReferenceEqualityComparer.Instance));

	/// <summary>Gives one text its meaning: layout whitespace at its ends is dropped, and inside it becomes one space.</summary>
	/// <param name="text">The text.</param>
	/// <param name="isStart">Whether the text starts its element's content.</param>
	/// <param name="isEnd">Whether the text ends its element's content.</param>
	public static string NormalizeText(string text, bool isStart, bool isEnd) {
		if (string.IsNullOrEmpty(text))
			return string.Empty;
		var start = 0;
		var end = text.Length;
		if (isStart) {
			// Leading whitespace with a line break is dropped up to its last line break; what follows on that line is indentation.
			var run = LeadingWhitespace(text);
			var lastBreak = text.LastIndexOf('\n', Math.Max(run - 1, 0), run);
			if (run > 0 && lastBreak >= 0)
				start = run;
		}
		if (isEnd && end > start) {
			var run = TrailingWhitespace(text, start);
			var firstBreak = run > 0 ? text.IndexOf('\n', end - run, run) : -1;
			if (firstBreak >= 0)
				end = firstBreak;
		}
		var builder = new StringBuilder(end - start);
		for (var index = start; index < end;) {
			if (!char.IsWhiteSpace(text[index])) {
				builder.Append(text[index++]);
				continue;
			}
			var runEnd = index;
			var hasBreak = false;
			while (runEnd < end && char.IsWhiteSpace(text[runEnd])) {
				hasBreak |= text[runEnd] is '\n' or '\r';
				runEnd++;
			}
			if (hasBreak)
				builder.Append(' ');
			else
				builder.Append(text, index, runEnd - index);
			index = runEnd;
		}
		return builder.ToString();
	}

	/// <summary>Removes the layout around verbatim text: a first line break, a last line of whitespace and the indentation all lines share.</summary>
	/// <param name="text">The text.</param>
	public static string NormalizeVerbatim(string text) {
		if (string.IsNullOrEmpty(text))
			return string.Empty;
		var lines = text.Replace("\r\n", "\n").Split('\n').ToList();
		if (lines.Count < 2 || !string.IsNullOrWhiteSpace(lines[0]))
			return text;
		lines.RemoveAt(0);
		if (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
			lines.RemoveAt(lines.Count - 1);
		var indentation = lines.Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => line.Length - line.TrimStart().Length).DefaultIfEmpty(0).Min();
		return string.Join("\n", lines.Select(line => line.Length >= indentation ? line[indentation..] : line.TrimStart()));
	}

	/// <summary>Gives a content list its meaning: adjacent texts are joined, layout whitespace is applied, and empty texts are dropped.</summary>
	/// <param name="content">Strings and inline elements.</param>
	public static object[] NormalizeContent(object[] content) {
		var joined = new List<object>(content.Length);
		foreach (var item in content) {
			if (item is string text && joined.Count > 0 && joined[^1] is string previous)
				joined[^1] = previous + text;
			else if (item != null)
				joined.Add(item);
		}
		var result = new List<object>(joined.Count);
		for (var index = 0; index < joined.Count; index++) {
			if (joined[index] is not string text) {
				result.Add(joined[index]);
				continue;
			}
			var normalized = NormalizeText(text, index == 0, index == joined.Count - 1);
			if (normalized.Length > 0)
				result.Add(normalized);
		}
		return result.ToArray();
	}

	private static void Normalize(object node, HashSet<object> visited) {
		if (node == null || node is string || !VisualMarkupVocabulary.IsModelType(node.GetType()) || !visited.Add(node))
			return;
		var isVerbatim = IsVerbatim(node.GetType());
		var properties = GetProperties(node.GetType());
		foreach (var property in properties.All) {
			var value = property.GetValue(node);
			switch (value) {
				case null when properties.EmptyByDefault.Contains(property):
					// The serializer leaves a list it found no element of as null, where the model's default is an empty list.
					property.SetValue(node, Array.CreateInstance(property.PropertyType.GetElementType()!, 0));
					break;
				case object[] content when property.PropertyType == typeof(object[]):
					var normalized = NormalizeContent(content);
					property.SetValue(node, normalized);
					foreach (var item in normalized)
						Normalize(item, visited);
					break;
				case string text when property.IsDefined(typeof(XmlTextAttribute)):
					property.SetValue(node, isVerbatim ? NormalizeVerbatim(text) : NormalizeText(text, true, true));
					break;
				case Array items:
					foreach (var item in items)
						Normalize(item, visited);
					break;
				case not null:
					Normalize(value, visited);
					break;
			}
		}
	}

	private static TypeProperties GetProperties(Type type) {
		if (!PropertiesByType.TryGetValue(type, out var properties))
			using (PropertiesByType.EnterWriteScope())
				if (!PropertiesByType.TryGetValue(type, out properties)) {
					var all = type
						.GetProperties(BindingFlags.Public | BindingFlags.Instance)
						.Where(property => property.GetIndexParameters().Length == 0 && property.SetMethod is { IsPublic: true } && !property.IsDefined(typeof(XmlIgnoreAttribute)))
						.Where(property => property.PropertyType == typeof(string) || property.PropertyType.IsArray || VisualMarkupVocabulary.IsModelType(property.PropertyType) && !property.PropertyType.IsEnum)
						.ToArray();

					// A list whose default is empty is never null; one whose default is null keeps null, which then means something.
					var prototype = type.IsAbstract ? null : Activator.CreateInstance(type);
					var emptyByDefault = all.Where(property => property.PropertyType.IsArray && prototype != null && property.GetValue(prototype) != null).ToHashSet();
					PropertiesByType.Add(type, properties = new TypeProperties(all, emptyByDefault));
				}
		return properties;
	}

	private static int LeadingWhitespace(string text) {
		var count = 0;
		while (count < text.Length && char.IsWhiteSpace(text[count]))
			count++;
		return count;
	}

	private static int TrailingWhitespace(string text, int start) {
		var count = 0;
		while (text.Length - count > start && char.IsWhiteSpace(text[text.Length - count - 1]))
			count++;
		return count;
	}

	/// <summary>The properties of a model class that reading visits, and the lists among them whose default is empty.</summary>
	/// <param name="All">The properties.</param>
	/// <param name="EmptyByDefault">The lists whose default is an empty list.</param>
	private sealed record TypeProperties(PropertyInfo[] All, HashSet<PropertyInfo> EmptyByDefault);
}
