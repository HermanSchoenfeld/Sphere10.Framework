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
/// A base whose subtypes have no such member asks the converter to write instead, with a second argument of true
/// (<c>[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]</c>). The converter then writes the discriminator its declaration
/// lists for the object's type, followed by the object's members as the serializer's contract describes them. It honours the member
/// order, a member's own converter, <c>ShouldSerialize</c> and <c>Specified</c> members and the null and default value handling, and
/// it does not write type names, reference identities or extension data.
/// </remarks>
public class JsonSubTypeConverter : JsonConverter {

	private static readonly SynchronizedDictionary<Type, SubTypeMap> _subTypeMaps = new();

	private readonly string _discriminatorMember;

	private readonly bool _writesDiscriminator;

	/// <summary>Creates a converter that reads every object as the fallback subtype of its base type.</summary>
	public JsonSubTypeConverter()
		: this(null) {
	}

	/// <summary>Creates a converter that selects the subtype by a member of the JSON object.</summary>
	/// <param name="discriminatorMember">The JSON name of the discriminator member, matched without regard to case.</param>
	public JsonSubTypeConverter(string discriminatorMember)
		: this(discriminatorMember, false) {
	}

	/// <summary>Creates a converter that selects the subtype by a member of the JSON object and may write that member itself.</summary>
	/// <param name="discriminatorMember">The JSON name of the discriminator member, matched without regard to case.</param>
	/// <param name="writesDiscriminator">
	/// True for subtypes that have no member for the discriminator, so that the converter writes it from the declaration.
	/// </param>
	public JsonSubTypeConverter(string discriminatorMember, bool writesDiscriminator) {
		_discriminatorMember = discriminatorMember;
		_writesDiscriminator = writesDiscriminator;
	}

	/// <summary>Whether this converter writes the discriminator. When false, writing is left to the serializer.</summary>
	public override bool CanWrite => _writesDiscriminator;

	/// <summary>Whether the type declares subtypes for this converter.</summary>
	/// <param name="objectType">The type asked about.</param>
	public override bool CanConvert(Type objectType)
		=> !GetSubTypeMap(objectType).IsEmpty;

	/// <summary>Writes an object with the discriminator its declaration lists for the object's type, followed by its members.</summary>
	/// <param name="writer">The writer the object is written to.</param>
	/// <param name="value">The object, or null.</param>
	/// <param name="serializer">The serializer whose contract and settings describe the members.</param>
	public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) {
		// A converter that was not asked to write is never called for it.
		if (!_writesDiscriminator)
			throw new NotSupportedException($"{nameof(JsonSubTypeConverter)} writes only when its declaration asks for it");

		// A null stays a null.
		if (value == null) {
			writer.WriteNull();
			return;
		}

		// The members come from the serializer's contract, so that names, order and member converters are the serializer's own.
		var type = value.GetType();
		if (serializer.ContractResolver.ResolveContract(type) is not JsonObjectContract contract)
			throw new JsonSerializationException($"Cannot write {type.Name} with its discriminator, because it is not written as a JSON object.");
		writer.WriteStartObject();

		// The discriminator comes first, unless the type has a member of that name, which then writes it as before.
		var hasDiscriminatorMember = contract.Properties.Any(property => string.Equals(property.PropertyName, _discriminatorMember, StringComparison.OrdinalIgnoreCase));
		if (_discriminatorMember != null && !hasDiscriminatorMember) {
			// The declaration is on the nearest base class or interface whose converter uses this discriminator and lists the type.
			var discriminator = type
				.GetAncestorTypes()
				.Where(declarer => declarer.GetCustomAttribute<JsonConverterAttribute>(false) is { } declared &&
					typeof(JsonSubTypeConverter).IsAssignableFrom(declared.ConverterType) &&
					string.Equals(declared.ConverterParameters?.FirstOrDefault() as string, _discriminatorMember, StringComparison.OrdinalIgnoreCase))
				.SelectMany(declarer => declarer.GetCustomAttributes<JsonSubTypeAttribute>(false))
				.FirstOrDefault(subType => subType.SubType == type);
			if (discriminator == null)
				throw new JsonSerializationException(
					$"Cannot write {type.Name}, because no base type lists it as a subtype for the discriminator '{_discriminatorMember}'."
				);
			writer.WritePropertyName(_discriminatorMember);
			serializer.Serialize(writer, discriminator.DiscriminatorValue);
		}

		// Each readable member follows, unless the contract or the settings leave it out.
		foreach (var property in contract.Properties) {
			if (property.Ignored || !property.Readable)
				continue;
			if (property.ShouldSerialize != null && !property.ShouldSerialize(value))
				continue;
			if (property.GetIsSpecified != null && !property.GetIsSpecified(value))
				continue;
			var memberValue = property.ValueProvider.GetValue(value);
			if (memberValue == null && (property.NullValueHandling ?? serializer.NullValueHandling) == NullValueHandling.Ignore)
				continue;
			var ignoresDefault = (property.DefaultValueHandling ?? serializer.DefaultValueHandling).HasFlag(DefaultValueHandling.Ignore);
			var defaultValue = property.DefaultValue ?? (property.PropertyType.IsValueType ? Activator.CreateInstance(property.PropertyType) : null);
			if (ignoresDefault && Equals(memberValue, defaultValue))
				continue;
			writer.WritePropertyName(property.PropertyName);
			if (memberValue != null && property.Converter is { CanWrite: true } memberConverter)
				memberConverter.WriteJson(writer, memberValue, serializer);
			else
				serializer.Serialize(writer, memberValue, property.PropertyType);
		}
		writer.WriteEndObject();
	}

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
			// Whoever wrote the JSON fixes the discriminator, so the message says what was written, what may be, and where it stands.
			var written = discriminatorMember == null ? null : json.GetValue(discriminatorMember, StringComparison.OrdinalIgnoreCase);
			var known = string.Join(", ", subType.GetCustomAttributes<JsonSubTypeAttribute>(false).Select(declared => declared.DiscriminatorValue));
			var place = (IJsonLineInfo)(written ?? json);
			var message = known.Length == 0
				? $"Cannot read {objectType.Name} as {subType.Name}, which is not a class with a parameterless constructor."
				: written == null
					? $"An object has no '{discriminatorMember}', so no {subType.Name} can be read from it. It must be one of {known}."
					: $"The {discriminatorMember} '{written}' names no {subType.Name}. It must be one of {known}.";
			throw new JsonSerializationException(message, json.Path, place.LineNumber, place.LinePosition, null);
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
