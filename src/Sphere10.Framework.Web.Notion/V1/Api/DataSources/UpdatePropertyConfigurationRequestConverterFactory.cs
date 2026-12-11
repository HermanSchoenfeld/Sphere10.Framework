// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Writes any <see cref="UpdatePropertyConfigurationRequest{T}"/> through the <see cref="UpdatePropertyConfigurationRequestConverter{T}"/>
/// of its own property type. A converter attribute cannot name an open generic converter, so the attribute names this converter
/// and it picks the closed one when it writes. It only writes.
/// </summary>
public class UpdatePropertyConfigurationRequestConverterFactory : JsonConverter {

	/// <summary>False, because an update is never read back from JSON.</summary>
	public override bool CanRead => false;

	/// <summary>True, because writing an update is all this converter does.</summary>
	public override bool CanWrite => true;

	/// <summary>Whether a type is an <see cref="UpdatePropertyConfigurationRequest{T}"/> of a property configuration.</summary>
	/// <param name="objectType">The type to check.</param>
	/// <returns>True when this converter writes the type.</returns>
	public override bool CanConvert(Type objectType)
		=> objectType.IsGenericType
			&& objectType.GetGenericTypeDefinition() == typeof(UpdatePropertyConfigurationRequest<>)
			&& typeof(DataSourcePropertyConfigRequest).IsAssignableFrom(objectType.GetGenericArguments()[0]);

	/// <summary>Writes an update with the converter of its own property type, or null when there is no update.</summary>
	/// <param name="writer">Receives the JSON.</param>
	/// <param name="value">The update to write, or null.</param>
	/// <param name="serializer">The serializer that writes the update's configuration.</param>
	public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) {
		// A missing update is written as null.
		if (value == null) {
			writer.WriteNull();
			return;
		}

		// The converter of the update's own property type writes it.
		var propertyType = value.GetType().GetGenericArguments()[0];
		var converterType = typeof(UpdatePropertyConfigurationRequestConverter<>).MakeGenericType(propertyType);
		var converter = (JsonConverter)Activator.CreateInstance(converterType);
		converter.WriteJson(writer, value, serializer);
	}

	/// <summary>Not supported, because an update is never read back from JSON.</summary>
	/// <param name="reader">Not used.</param>
	/// <param name="objectType">Not used.</param>
	/// <param name="existingValue">Not used.</param>
	/// <param name="serializer">Not used.</param>
	/// <returns>Nothing, because the call always fails.</returns>
	public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
		=> throw new NotImplementedException("Deserialization is not implemented for UpdatePropertyConfigurationRequest.");
}
