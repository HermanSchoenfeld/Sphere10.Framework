// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// Reads and writes one item of a form's text in JSON: a string as a JSON string, and a <see cref="FormInline"/> element as an object whose
/// <c>type</c> names it, such as <c>["Thanks ", { "type": "bold", "content": ["{FirstName}"] }]</c>.
/// </summary>
public sealed class FormContentJsonConverter : JsonConverter {

	/// <inheritdoc />
	public override bool CanConvert(Type objectType) => objectType == typeof(object) || typeof(FormInline).IsAssignableFrom(objectType);

	/// <inheritdoc />
	public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
		=> reader.TokenType switch {
			JsonToken.Null => null,
			JsonToken.StartObject => serializer.Deserialize<FormInline>(reader),
			JsonToken.String or JsonToken.Integer or JsonToken.Float or JsonToken.Boolean => Convert.ToString(reader.Value, CultureInfo.InvariantCulture),
			_ => throw new JsonSerializationException($"Text holds strings and inline elements, not {reader.TokenType}.")
		};

	/// <inheritdoc />
	public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) {
		switch (value) {
			case null:
				writer.WriteNull();
				break;
			case FormInline inline:
				serializer.Serialize(writer, inline, typeof(FormInline));
				break;
			default:
				writer.WriteValue(value.ToString());
				break;
		}
	}
}
