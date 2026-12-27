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
using System.Xml;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Reads markup once before it is deserialized, to find its root and to check what the serializer cannot place: names in namespaces, the
/// addresses of safe markup, embedded pages in safe markup, and theme names.
/// </summary>
internal static class VisualMarkupScanner {
	private const string SchemaInstanceNamespace = "http://www.w3.org/2001/XMLSchema-instance";
	private static readonly HashSet<string> LinkAttributes = new(StringComparer.Ordinal) { "url" };
	private static readonly HashSet<string> PictureAttributes = new(StringComparer.Ordinal) { "cover", "image", "contentImage", "icon", "background" };

	/// <summary>What a scan found.</summary>
	/// <param name="RootName">The name of the first element at the top, or null when there is none.</param>
	/// <param name="TopLevelElements">How many elements are at the top.</param>
	/// <param name="CanDeserialize">Whether the markup is well formed and holds nothing the serializer would misread.</param>
	/// <param name="Places">
	/// The place of each element's name, by the place of the node after the element, and of each attribute's name, by the place of its value.
	/// The serializer reports an unknown element when it has read past it and an unknown attribute when it has read its value; these give the
	/// author the name.
	/// </param>
	/// <param name="Owners">
	/// The name of the element that holds each element, attribute and text, by the place of the element's name, the attribute's name and the
	/// text, so that a problem names the element as the author wrote it.
	/// </param>
	public readonly record struct Scan(
		string RootName,
		int TopLevelElements,
		bool CanDeserialize,
		IReadOnlyDictionary<(int Line, int Column), (int Line, int Column)> Places,
		IReadOnlyDictionary<(int Line, int Column), string> Owners
	);

	/// <summary>Scans markup, reporting what it finds wrong.</summary>
	/// <param name="markup">The markup, with any XML declaration blanked out, so it reads as a fragment at the same places.</param>
	/// <param name="options">How the markup is read.</param>
	/// <param name="problems">Where problems are reported.</param>
	public static Scan Run(string markup, VisualMarkupOptions options, List<VisualMarkupProblem> problems) {
		var settings = new XmlReaderSettings {
			ConformanceLevel = ConformanceLevel.Fragment,
			DtdProcessing = DtdProcessing.Prohibit,
			XmlResolver = null,
			// Comments and instructions stay, so the nodes are those the serializer's reader sees.
			IgnoreComments = false,
			IgnoreProcessingInstructions = false
		};
		string rootName = null;
		var topLevel = 0;
		var canDeserialize = true;
		var places = new Dictionary<(int Line, int Column), (int Line, int Column)>();
		var owners = new Dictionary<(int Line, int Column), string>();
		var open = new Stack<(int Line, int Column)>();
		var openNames = new Stack<string>();
		(int Line, int Column)? ended = null;
		try {
			using var reader = XmlReader.Create(new StringReader(markup), settings);
			var lineInfo = (IXmlLineInfo)reader;
			while (reader.Read()) {
				var place = (lineInfo.LineNumber, lineInfo.LinePosition);
				if (ended != null)
					places.TryAdd(place, ended.Value);
				ended = null;
				if (reader.NodeType == XmlNodeType.EndElement) {
					ended = open.Count > 0 ? open.Pop() : null;
					openNames.TryPop(out _);
				}
				if (reader.NodeType is XmlNodeType.Text or XmlNodeType.CDATA && openNames.TryPeek(out var holder))
					owners.TryAdd(place, holder);
				if (reader.NodeType != XmlNodeType.Element)
					continue;
				var element = reader.LocalName;
				if (openNames.TryPeek(out var parent))
					owners.TryAdd(place, parent);
				if (VisualMarkupVocabulary.FormOnlyElements.Contains(element) && !openNames.Contains(VisualMarkupVocabulary.ElementNameOf(typeof(Forms.EmbeddedForm)))) {
					// A field has a meaning only in the form that binds, checks and posts it.
					problems.Add(Error(lineInfo, $"<{element}> stands only inside a <Form>."));
					canDeserialize = false;
				}
				if (reader.IsEmptyElement)
					ended = place;
				else {
					open.Push(place);
					openNames.Push(element);
				}
				if (reader.Depth == 0) {
					topLevel++;
					rootName ??= reader.LocalName;
				}
				if (reader.NamespaceURI.Length > 0) {
					problems.Add(Error(lineInfo, $"<{reader.Name}> is in a namespace, which markup does not use."));
					canDeserialize = false;
				}
				if (options.Vocabulary.IsSafe && element == nameof(Token)) {
					// A token's value is drawn as markup into the page's templates.
					problems.Add(Error(lineInfo, "A token is not allowed in safe markup, because its value is drawn as HTML."));
					canDeserialize = false;
				}
				if (reader.MoveToFirstAttribute()) {
					do {
						if (reader.Prefix == "xmlns" || reader.Name == "xmlns") {
							// A namespace declaration places nothing by itself; an element or attribute that uses it is reported.
							continue;
						}
						if (reader.NamespaceURI == SchemaInstanceNamespace && reader.LocalName is "noNamespaceSchemaLocation" or "schemaLocation") {
							// An editor's pointer to a schema says nothing about the content, and the serializer passes over it.
							continue;
						}
						if (reader.NamespaceURI.Length > 0) {
							problems.Add(Error(lineInfo, $"The attribute {reader.Name} of <{element}> is in a namespace, which markup does not use."));
							canDeserialize = false;
							continue;
						}
						var name = reader.LocalName;
						var namePlace = (lineInfo.LineNumber, lineInfo.LinePosition);
						owners.TryAdd(namePlace, element);
						CheckAttribute(element, name, reader.Value, options, lineInfo, problems);
						if (reader.ReadAttributeValue())
							places.TryAdd((lineInfo.LineNumber, lineInfo.LinePosition), namePlace);
					} while (reader.MoveToNextAttribute());
					reader.MoveToElement();
				}
			}
		} catch (XmlException exception) {
			problems.Add(new VisualMarkupProblem(VisualMarkupSeverity.Error, exception.LineNumber, exception.LinePosition, StripPlace(exception.Message)));
			canDeserialize = false;
		}
		if (ended != null) {
			// The last element is followed by the end of a root made for content, whose name starts two characters after the markup's end.
			var lines = markup.Split('\n');
			places.TryAdd((lines.Length, lines[^1].Length + 3), ended.Value);
		}
		return new Scan(rootName, topLevel, canDeserialize, places, owners);
	}

	private static void CheckAttribute(string element, string attribute, string value, VisualMarkupOptions options, IXmlLineInfo place, List<VisualMarkupProblem> problems) {
		if (options.Vocabulary.IsSafe) {
			if (LinkAttributes.Contains(attribute) && !IsSafeLink(value))
				problems.Add(Error(place, $"The {attribute} of <{element}> may only be an http, https or mailto address, or an anchor (#name) of the page."));
			else if (PictureAttributes.Contains(attribute) && (attribute != "icon" || VisualFormatting.IsImageIcon(value)) && !IsWebAddress(value))
				problems.Add(Error(place, $"The {attribute} of <{element}> may only be an http or https address."));
			else if (element == nameof(ReferenceBlock) && attribute == "embedded" && value.Trim() == "true")
				problems.Add(Error(place, "An embedded page is not allowed in safe markup."));
		}
		if (options.Themes == null)
			return;
		if (attribute == "themes")
			foreach (var theme in value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
				if (!options.Themes.Contains(theme))
					problems.Add(Warning(place, $"No theme is named {theme}."));
		if (attribute == "separator" && value.Trim().Length > 0 && !options.Themes.Contains(SeparatorTheme(value.Trim())))
			problems.Add(Warning(place, $"No theme draws the separator {value.Trim()}; it needs a theme named {SeparatorTheme(value.Trim())}."));
	}

	/// <summary>The name of the theme that draws a separator.</summary>
	/// <param name="separator">The separator's name.</param>
	public static string SeparatorTheme(string separator) => "separator_" + separator;

	private static bool IsSafeLink(string value) {
		var address = value.Trim();
		if (address.Length == 0 || address.StartsWith('#'))
			return true;
		return Uri.TryCreate(address, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeMailto);
	}

	private static bool IsWebAddress(string value) {
		var address = value.Trim();
		return address.Length == 0 || Uri.TryCreate(address, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
	}

	private static VisualMarkupProblem Error(IXmlLineInfo place, string message) => new(VisualMarkupSeverity.Error, place.LineNumber, place.LinePosition, message);

	private static VisualMarkupProblem Warning(IXmlLineInfo place, string message) => new(VisualMarkupSeverity.Warning, place.LineNumber, place.LinePosition, message);

	/// <summary>Removes the "Line 2, position 3." that an XML exception appends, because a problem carries its place.</summary>
	/// <param name="message">The exception's message.</param>
	internal static string StripPlace(string message) {
		var index = message.LastIndexOf(" Line ", StringComparison.Ordinal);
		return index > 0 ? message[..index] : message;
	}
}
