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

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// Reads form markup once before it is deserialized, to find its root and to check what the serializer cannot place: names in namespaces, the
/// addresses of safe markup, and theme names.
/// </summary>
internal static class FormMarkupScanner {
	private const string SchemaInstanceNamespace = "http://www.w3.org/2001/XMLSchema-instance";
	private const string TokenElement = "Token";
	private static readonly HashSet<string> LinkAttributes = new(StringComparer.Ordinal) { "url" };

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
	public static Scan Run(string markup, FormMarkupOptions options, List<FormMarkupProblem> problems) {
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
				if (FormMarkupVocabulary.FormOnlyElements.Contains(element) && !openNames.Contains(nameof(Form))) {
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
				if (options.IsSafe && element == TokenElement) {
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
			problems.Add(new FormMarkupProblem(FormMarkupSeverity.Error, exception.LineNumber, exception.LinePosition, StripPlace(exception.Message)));
			canDeserialize = false;
		}
		return new Scan(rootName, topLevel, canDeserialize, places, owners);
	}

	/// <summary>Removes the "Line 2, position 3." that an XML exception appends, because a problem carries its place.</summary>
	/// <param name="message">The exception's message.</param>
	public static string StripPlace(string message) {
		var index = message.LastIndexOf(" Line ", StringComparison.Ordinal);
		return index > 0 ? message[..index] : message;
	}

	private static void CheckAttribute(string element, string attribute, string value, FormMarkupOptions options, IXmlLineInfo place, List<FormMarkupProblem> problems) {
		if (options.IsSafe && LinkAttributes.Contains(attribute) && !IsSafeLink(value))
			problems.Add(Error(place, $"The {attribute} of <{element}> may only be an http, https or mailto address, or an anchor (#name) of the page."));
		if (options.Themes != null && attribute == "themes")
			foreach (var theme in value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
				if (!options.Themes.Contains(theme))
					problems.Add(new FormMarkupProblem(FormMarkupSeverity.Warning, place.LineNumber, place.LinePosition, $"No theme is named {theme}."));
	}

	private static bool IsSafeLink(string value) {
		var address = value.Trim();
		if (address.Length == 0 || address.StartsWith('#'))
			return true;
		return Uri.TryCreate(address, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeMailto);
	}

	private static FormMarkupProblem Error(IXmlLineInfo place, string message) => new(FormMarkupSeverity.Error, place.LineNumber, place.LinePosition, message);
}
