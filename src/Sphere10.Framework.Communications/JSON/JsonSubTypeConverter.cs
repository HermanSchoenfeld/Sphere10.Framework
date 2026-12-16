// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Reads a JSON object as the subtype that one of its members, the discriminator, names. Put the converter on the base class or
/// interface with the name of the discriminator member, and list the subtypes beside it with <see cref="JsonSubTypeAttribute"/> and
/// <see cref="JsonFallbackSubTypeAttribute"/>:
/// <code>
/// [JsonConverter(typeof(JsonSubTypeConverter), "type")]
/// [JsonSubType(typeof(Circle), "circle")]
/// [JsonSubType(typeof(Square), "square")]
/// [JsonFallbackSubType(typeof(UnknownShape))]
/// public abstract class Shape { }
/// </code>
/// </summary>
/// <remarks>
/// A subtype needs a parameterless constructor, and it may carry the converter itself with another discriminator, by which it is then
/// resolved further. An object whose discriminator selects nothing is read as the fallback subtype, or as the requested type when no
/// fallback is declared. Writing is left to the serializer, so the discriminator is written only when the type has a member for it.
/// </remarks>
public class JsonSubTypeConverter : JsonConverter {

	private static readonly SynchronizedDictionary<Type, SubTypeMap> _subTypeMaps = new();

	private readonly string _discriminatorMember;

	/// <summary>Creates a converter that reads every object as the fallback subtype of its base type.</summary>
	public JsonSubTypeConverter()
		: this(null) {
	}

	/// <summary>Creates a converter that selects the subtype by a member of the JSON object.</summary>
	/// <param name="discriminatorMember">The JSON name of the discriminator member, matched without regard to case.</param>
	public JsonSubTypeConverter(string discriminatorMember)
		=> _discriminatorMember = discriminatorMember;

	/// <summary>False, because writing is left to the serializer.</summary>
	public override bool CanWrite => false;

	/// <summary>Whether the type declares subtypes for this converter.</summary>
	/// <param name="objectType">The type asked about.</param>
	public override bool CanConvert(Type objectType)
		=> !GetSubTypeMap(objectType).IsEmpty;

	/// <summary>Not supported, because writing is left to the serializer.</summary>
	/// <param name="writer">Not used.</param>
	/// <param name="value">Not used.</param>
	/// <param name="serializer">Not used.</param>
	public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
		=> throw new NotSupportedException($"{nameof(JsonSubTypeConverter)} only reads");

	/// <summary>Reads the JSON object at the reader as the subtype its discriminator selects.</summary>
	/// <param name="reader">The reader, positioned at the object or at a null.</param>
	/// <param name="objectType">The base type, or a subtype, that the caller asked for.</param>
	/// <param name="existingValue">Not used, because a new object is always created.</param>
	/// <param name="serializer">The serializer that reads the subtype's members.</param>
	public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer) {
		// A null stays a null.
		if (reader.TokenType == JsonToken.Null)
			return null;

		// Read the whole object first, because the discriminator can stand anywhere in it. Its strings stay as they are written, so
		// that text which only looks like a date reaches a string member unchanged.
		var json = (JObject)reader.LoadTokenAsWritten();

		// Follow the discriminators down to the subtype. A subtype that carries the converter itself is resolved by its own discriminator.
		var subType = objectType;
		var discriminatorMember = _discriminatorMember;
		while (true) {
			var map = GetSubTypeMap(subType);
			var discriminator = discriminatorMember == null ? null : json.GetValue(discriminatorMember, StringComparison.OrdinalIgnoreCase);
			var selected = map.Find(discriminator, serializer) ?? map.Fallback;
			if (selected == null || selected == subType)
				break;
			subType = selected;
			var nested = subType.GetCustomAttribute<JsonConverterAttribute>(false);
			if (nested == null || !typeof(JsonSubTypeConverter).IsAssignableFrom(nested.ConverterType))
				break;
			discriminatorMember = nested.ConverterParameters?.FirstOrDefault() as string;
		}

		// Create the subtype and fill it from the object, which reads the members without coming back to this converter.
		if (serializer.ContractResolver.ResolveContract(subType) is not JsonObjectContract { DefaultCreator: not null } contract) {
			throw new JsonSerializationException(
				$"Cannot read {objectType.Name} as {subType.Name}, which is not a class with a parameterless constructor. " +
				$"The discriminator '{_discriminatorMember}' may have selected no declared subtype."
			);
		}
		var value = contract.DefaultCreator();
		using var subReader = json.CreateReader();
		subReader.Culture = reader.Culture;
		subReader.DateFormatString = reader.DateFormatString;
		subReader.DateParseHandling = reader.DateParseHandling;
		subReader.DateTimeZoneHandling = reader.DateTimeZoneHandling;
		subReader.FloatParseHandling = reader.FloatParseHandling;
		subReader.MaxDepth = reader.MaxDepth;
		serializer.Populate(subReader, value);
		return value;
	}

	/// <summary>
	/// Gives the subtypes a type declares, read once per type. Inherited declarations are left out, so that a subtype is not resolved to itself.
	/// </summary>
	/// <param name="type">The base type.</param>
	private static SubTypeMap GetSubTypeMap(Type type) {
		// A type read before is found under the read scope
		using (_subTypeMaps.EnterReadScope())
			if (_subTypeMaps.TryGetValue(type, out var found))
				return found;

		// The first reader of a type reads its attributes
		using (_subTypeMaps.EnterWriteScope()) {
			if (!_subTypeMaps.TryGetValue(type, out var found))
				_subTypeMaps.Add(
					type,
					found = new SubTypeMap(type.GetCustomAttributes<JsonSubTypeAttribute>(false).ToArray(), type.GetCustomAttribute<JsonFallbackSubTypeAttribute>(false)?.SubType)
				);
			return found;
		}
	}

	#region Inner Types

	/// <summary>The subtypes one base type declares and its fallback.</summary>
	private sealed class SubTypeMap {
		private readonly JsonSubTypeAttribute[] _subTypes;

		/// <summary>Creates the map.</summary>
		/// <param name="subTypes">The declared subtypes.</param>
		/// <param name="fallback">The fallback subtype, or null for none.</param>
		public SubTypeMap(JsonSubTypeAttribute[] subTypes, Type fallback) {
			_subTypes = subTypes;
			Fallback = fallback;
		}

		/// <summary>The subtype read when the discriminator selects none, or null for none.</summary>
		public Type Fallback { get; }

		/// <summary>Whether the base type declares neither subtypes nor a fallback.</summary>
		public bool IsEmpty => _subTypes.Length == 0 && Fallback == null;

		/// <summary>Returns the subtype a discriminator value selects, or null when it selects none.</summary>
		/// <param name="discriminator">The value read from the JSON object, or null when the member is missing.</param>
		/// <param name="serializer">The serializer that converts the value to an enumeration.</param>
		public Type Find(JToken discriminator, JsonSerializer serializer) {
			// A missing or null discriminator selects nothing.
			if (discriminator == null || discriminator.Type == JTokenType.Null || _subTypes.Length == 0)
				return null;

			// Text is compared as it is written.
			if (_subTypes[0].DiscriminatorValue is string) {
				var text = discriminator.Type == JTokenType.String ? (string)discriminator : discriminator.ToString(Formatting.None);
				return _subTypes.FirstOrDefault(subType => text.Equals(subType.DiscriminatorValue))?.SubType;
			}

			// Any other value, such as an enumeration, is read as the declared values' type. One that cannot be read selects nothing.
			object value;
			try {
				value = discriminator.ToObject(_subTypes[0].DiscriminatorValue.GetType(), serializer);
			} catch (JsonException) {
				return null;
			}
			return _subTypes.FirstOrDefault(subType => Equals(value, subType.DiscriminatorValue))?.SubType;
		}
	}

	#endregion
}
