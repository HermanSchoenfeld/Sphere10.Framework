// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// Reads and writes a <see cref="RecordBox{T}"/>. Notion sends a record as <c>{ role, value }</c> and, for some records, with that
/// box nested inside another. Reading descends to the innermost box, and writing always produces a single one.
/// </summary>
public class RecordBoxConverter : JsonConverter {

	/// <inheritdoc />
	public override bool CanConvert(Type objectType)
		=> typeof(IRecordBox).IsAssignableFrom(objectType);

	/// <inheritdoc />
	public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer) {
		// A missing box stays missing.
		if (reader.TokenType == JsonToken.Null)
			return null;

		// Descend through the boxes. The role beside the record is the one that counts.
		var record = reader.LoadTokenAsWritten();
		string role = null;
		while (record is JObject wrapper && wrapper["value"] is JObject inner) {
			role = (string)wrapper["role"] ?? role;
			record = inner;
		}

		// A box without a record inside it, which Notion sends for a record the caller may not read, keeps its role alone.
		var contract = (JsonObjectContract)serializer.ContractResolver.ResolveContract(objectType);
		var box = (IRecordBox)contract.DefaultCreator();
		box.Role = role ?? (string)(record as JObject)?["role"];
		if (record is JObject content && content["id"] != null)
			box.Value = content.ToObject(box.ValueType, serializer);
		return box;
	}

	/// <inheritdoc />
	public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) {
		// A single box, whatever nesting the record arrived in.
		var box = (IRecordBox)value;
		writer.WriteStartObject();
		writer.WritePropertyName("role");
		writer.WriteValue(box.Role);
		writer.WritePropertyName("value");
		serializer.Serialize(writer, box.Value);
		writer.WriteEndObject();
	}
}
