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
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Sphere10.Framework.Communications;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// Pairs the objects of a graph that the JSON serializer read with the JSON objects of the text they were read from, so that a
/// problem with an object can be shown at its line. It asks the serializer's own contracts which property each member is read from,
/// and so holds no property name of its own.
/// </summary>
/// <remarks>
/// What no member claims is collected as unread. That is a property the types do not know, a property written a second time, and
/// anything after the end of the definition. The serializer passes over each of these without a word.
/// </remarks>
internal sealed class FormJsonMap : FormMapBase {
	private readonly IContractResolver _contracts = JsonSerializer.CreateDefault().ContractResolver;
	private readonly string[] _lines;

	/// <summary>Maps an object graph to the text it was read from.</summary>
	/// <param name="root">The object the serializer returned.</param>
	/// <param name="json">The text, which the serializer has read without an error.</param>
	public FormJsonMap(object root, string json) {
		// The text is parsed into nodes that keep a property written twice, which the serializer's own tree would drop
		Guard.ArgumentNotNull(root, nameof(root));
		Guard.ArgumentNotNull(json, nameof(json));
		_lines = json.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
		using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
		if (!ReadToken(reader))
			return;
		var document = ReadNode(reader);
		if (document.Members != null)
			Map(root, document, "Form");

		// The serializer stops at the end of the definition and never sees what follows it, which may not even be JSON
		try {
			if (ReadToken(reader))
				AddUnread("The text after the end of the definition is not read", (reader.LineNumber, reader.LinePosition));
		} catch (JsonReaderException error) {
			AddUnread("The text after the end of the definition is not read", (error.LineNumber, error.LinePosition));
		}
	}

	// Pairs an object with its JSON object and the objects of its members with the JSON inside, and collects what no member reads.
	private void Map(object value, JsonNode node, string name) {
		// An object whose contract has no members, such as a dictionary, knows every property
		if (_contracts.ResolveContract(value.GetType()) is not JsonObjectContract contract)
			return;
		using var scope = EnterObject(value, (node.Line, node.Column));

		// The property that names the kind of an object belongs to its converter, and names the object to its author as well
		var discriminator = value.GetType().GetCustomAttribute<JsonConverterAttribute>(true) is { } converter && typeof(JsonSubTypeConverter).IsAssignableFrom(converter.ConverterType)
			? converter.ConverterParameters?.FirstOrDefault() as string
			: null;
		var kind = node.Members.LastOrDefault(member => string.Equals(member.Name, discriminator, StringComparison.OrdinalIgnoreCase))?.Value.Text;
		name = string.IsNullOrEmpty(kind) ? name : kind;

		// The serializer finds a member by its exact name or else without regard to case, and the last property written for it is kept
		var written = node.Members
			.Select(member => (Json: member, Read: contract.Properties.GetClosestMatchProperty(member.Name)))
			.GroupBy(
				member => member.Read?.PropertyName ?? (string.Equals(member.Json.Name, discriminator, StringComparison.OrdinalIgnoreCase) ? discriminator : member.Json.Name),
				StringComparer.Ordinal
			);
		foreach (var group in written) {
			var (json, read) = group.Last();
			foreach (var dropped in group.SkipLast(1).Select(member => member.Json))
				AddUnread($"The property '{dropped.Name}' is written more than once in '{name}', and only the last is read", (dropped.Line, dropped.Column));
			if (read == null || read.Ignored || !read.Writable) {
				if (group.Key != discriminator)
					AddUnread($"The property '{json.Name}' is not known in '{name}' and is not read", (json.Line, json.Column));
				continue;
			}

			// The objects of the member pair with the JSON objects in their order, as long as both agree on how many there are
			object[] values = read.ValueProvider.GetValue(value) switch {
				Array items => items.Cast<object>().ToArray(),
				null => [],
				var single => [single]
			};
			var nodes = json.Value.Items ?? [json.Value];
			if (values.Length != nodes.Count)
				continue;
			for (var index = 0; index < values.Length; index++)
				if (values[index] is { } item and not string && nodes[index].Members != null)
					Map(item, nodes[index], json.Name);
		}
	}

	// The value the reader stands at, with everything inside it. The reader ends at the value's last token.
	private JsonNode ReadNode(JsonReader reader) {
		// A bracket is one character, so the reader's place after it is the place of the bracket counted from one
		var place = (IJsonLineInfo)reader;
		var (line, column) = (place.LineNumber, place.LinePosition);
		switch (reader.TokenType) {
			case JsonToken.StartObject: {
				var members = new List<JsonMember>();
				while (ReadToken(reader) && reader.TokenType != JsonToken.EndObject) {
					var name = (string)reader.Value;
					var (nameLine, nameColumn) = (place.LineNumber, FindNameColumn(place.LineNumber, place.LinePosition));
					ReadToken(reader);
					members.Add(new JsonMember(name, nameLine, nameColumn, ReadNode(reader)));
				}
				return new JsonNode(line, column, null, members, null);
			}
			case JsonToken.StartArray: {
				var items = new List<JsonNode>();
				while (ReadToken(reader) && reader.TokenType != JsonToken.EndArray)
					items.Add(ReadNode(reader));
				return new JsonNode(line, column, null, null, items);
			}
			default:
				return new JsonNode(line, column, reader.Value as string, null, null);
		}
	}

	// The reader stands after the colon of a property, and an author looks for its name, which starts before the colon on that line.
	private int FindNameColumn(int line, int afterColon) {
		// A name is quoted, or a bare word in the lenient syntax the serializer also reads
		var before = _lines[line - 1][..Math.Max(0, afterColon - 1)].TrimEnd();
		if (before.Length == 0)
			return afterColon;
		var start = before[^1] is '"' or '\'' && before.Length > 1
			? before.LastIndexOf(before[^1], before.Length - 2)
			: before.Length - before.Reverse().TakeWhile(character => char.IsLetterOrDigit(character) || character is '_' or '$').Count();
		return Math.Max(0, start) + 1;
	}

	// Moves to the next token that is no comment. False at the end of the text.
	private static bool ReadToken(JsonReader reader) {
		// A comment is not part of the definition
		while (reader.Read())
			if (reader.TokenType != JsonToken.Comment)
				return true;
		return false;
	}

	#region Inner Types

	/// <summary>A value of the text with its place. An object has members, an array has items, and text has its text.</summary>
	private sealed record JsonNode(int Line, int Column, string Text, List<JsonMember> Members, List<JsonNode> Items);

	/// <summary>A property of a JSON object with the place of its name.</summary>
	private sealed record JsonMember(string Name, int Line, int Column, JsonNode Value);

	#endregion
}
