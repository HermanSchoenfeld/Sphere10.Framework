// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// Reads and writes a <see cref="Decoration"/> in Notion's array form. A value that is not in that form, which Notion sends for a few
/// properties, is read as a run of its text.
/// </summary>
public class DecorationConverter : JsonConverter<Decoration> {

	/// <inheritdoc />
	public override Decoration ReadJson(JsonReader reader, Type objectType, Decoration existingValue, bool hasExistingValue, JsonSerializer serializer) {
		// A missing run stays missing.
		if (reader.TokenType == JsonToken.Null)
			return null;
		return FromToken(reader.LoadTokenAsWritten());
	}

	/// <inheritdoc />
	public override void WriteJson(JsonWriter writer, Decoration value, JsonSerializer serializer) {
		// The text comes first, and the formats follow only when there are any.
		writer.WriteStartArray();
		writer.WriteValue(value.Text);
		if (value.Formats is { Length: > 0 }) {
			writer.WriteStartArray();
			foreach (var format in value.Formats) {
				writer.WriteStartArray();
				writer.WriteValue(format.Type);
				format.Value?.WriteTo(writer);
				writer.WriteEndArray();
			}
			writer.WriteEndArray();
		}
		writer.WriteEndArray();
	}

	/// <summary>Makes a run of a JSON value: the array form, or any other value as its text.</summary>
	/// <param name="token">The value Notion sent.</param>
	internal static Decoration FromToken(JToken token) {
		// Anything but an array is taken as text.
		if (token is not JArray array)
			return new Decoration(token.Type == JTokenType.String ? (string)token : token.ToString(Formatting.None));

		// The first element is the text and the second the formats, each an array of its kind and value.
		var text = array.Count == 0 ? string.Empty : array[0].Type == JTokenType.String ? (string)array[0] : array[0].ToString(Formatting.None);
		var formats = array.Count > 1 && array[1] is JArray formatArray
			? formatArray
				.OfType<JArray>()
				.Where(format => format.Count > 0)
				.Select(format => new DecorationFormat((string)format[0], format.Count > 1 ? format[1] : null))
				.ToArray()
			: [];
		return new Decoration(text, formats);
	}
}
