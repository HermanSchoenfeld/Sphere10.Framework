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
/// Reads and writes a <see cref="PropertyMap"/>. A property is normally an array of runs. A value in any other form is read as one
/// run of its text, so a block with an unusual property still loads.
/// </summary>
public class PropertyMapConverter : JsonConverter<PropertyMap> {

	/// <inheritdoc />
	public override PropertyMap ReadJson(JsonReader reader, Type objectType, PropertyMap existingValue, bool hasExistingValue, JsonSerializer serializer) {
		// A block without properties has none, and so does one whose properties are not an object.
		if (reader.TokenType == JsonToken.Null)
			return null;
		var map = new PropertyMap();
		if (reader.LoadTokenAsWritten() is not JObject properties)
			return map;

		// Each property is its runs. Whatever is not an array of them becomes a single run.
		foreach (var property in properties.Properties()) {
			map[property.Name] = property.Value switch {
				JArray runs => runs.Select(DecorationConverter.FromToken).ToArray(),
				{ Type: JTokenType.Null } => [],
				var other => [DecorationConverter.FromToken(other)]
			};
		}
		return map;
	}

	/// <inheritdoc />
	public override void WriteJson(JsonWriter writer, PropertyMap value, JsonSerializer serializer) {
		// Every property is written as its array of runs.
		writer.WriteStartObject();
		foreach (var (name, decorations) in value) {
			writer.WritePropertyName(name);
			serializer.Serialize(writer, decorations);
		}
		writer.WriteEndObject();
	}
}
