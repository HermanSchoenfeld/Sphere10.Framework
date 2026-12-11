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

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Writes an <see cref="UpdatePropertyConfigurationRequest{T}"/> as one flat JSON object, with the members of the property's
/// configuration beside the new name. It only writes.
/// </summary>
/// <typeparam name="T">The configuration of the property's type.</typeparam>
public class UpdatePropertyConfigurationRequestConverter<T> : JsonConverter<UpdatePropertyConfigurationRequest<T>> where T : DataSourcePropertyConfigRequest {

	/// <summary>False, because an update is never read back from JSON.</summary>
	public override bool CanRead => false;

	/// <summary>Writes the update as one JSON object that holds its name and the members of its configuration, each only when given.</summary>
	/// <param name="writer">Receives the JSON.</param>
	/// <param name="value">The update to write.</param>
	/// <param name="serializer">The serializer that writes the configuration, so its settings apply to it.</param>
	public override void WriteJson(JsonWriter writer, UpdatePropertyConfigurationRequest<T> value, JsonSerializer serializer) {
		// The new name comes first, when there is one.
		writer.WriteStartObject();
		if (value.Name != null) {
			writer.WritePropertyName("name");
			writer.WriteValue(value.Name);
		}

		// The members of the configuration follow beside the name, not under a member of their own.
		if (value.PropertyRequest != null) {
			var configuration = JObject.FromObject(value.PropertyRequest, serializer);
			foreach (var member in configuration.Properties())
				member.WriteTo(writer);
		}
		writer.WriteEndObject();
	}

	/// <summary>Not supported, because an update is never read back from JSON.</summary>
	/// <param name="reader">Not used.</param>
	/// <param name="objectType">Not used.</param>
	/// <param name="existingValue">Not used.</param>
	/// <param name="hasExistingValue">Not used.</param>
	/// <param name="serializer">Not used.</param>
	/// <returns>Nothing, because the call always fails.</returns>
	public override UpdatePropertyConfigurationRequest<T> ReadJson(
		JsonReader reader,
		Type objectType,
		UpdatePropertyConfigurationRequest<T> existingValue,
		bool hasExistingValue,
		JsonSerializer serializer
	)
		=> throw new NotImplementedException("Deserialization is not implemented for UpdatePropertyConfigurationRequest.");
}
