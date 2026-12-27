// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

#define USE_FAST_REFLECTION
#if __IOS__
#undef USE_FAST_REFLECTION
#endif

using System.Collections.Generic;
using System;
using System.Globalization;
using System.IO;
using Sphere10.Framework;

#if USE_FAST_REFLECTION
#endif

// ReSharper disable CheckNamespace
namespace Tools {

	public static class Object {

		public static object Create(string typeName, params object[] args) {
			return TypeActivator.Activate(typeName, args);
		}

		public static object Create(Type targetType, params object[] args) {
			return TypeActivator.Activate(targetType, args);
		}

		public static Type ResolveType(string fullName) {
			return TypeResolver.Resolve(fullName);
		}

		public static object ChangeType(object value, Type targetType) {
			return TypeChanger.ChangeType(value, targetType);
		}

		public static T ChangeType<T>(object value) {
			return TypeChanger.ChangeType<T>(value);
		}

		public static object SanitizeObject(object obj) {
			return TypeChanger.SanitizeObject(obj);
		}

		public static T Clone<T>(T obj, bool deepClone = false, IEnumerable<Type> dontClone = null) {
			return (T)CloneObject(obj, deepClone, dontClone);
		}

		public static object CloneObject(object obj, bool deepClone = false, IEnumerable<Type> dontClone = null) {
			IObjectCloner cloner;
			cloner = deepClone ? (IObjectCloner)new DeepObjectCloner(dontClone) : new ShallowObjectCloner();
			return cloner.Clone(obj);
		}

		public static void CopyMembers(object source, object dest, bool deepCopy = false) {
			IObjectCloner cloner;
			cloner = deepCopy ? (IObjectCloner)new DeepObjectCloner() : new ShallowObjectCloner();
			cloner.Copy(source, dest);
		}

		public static bool Compare(object obj1, object obj2) {
			var comparer = new DeepObjectComparer();
			return comparer.Equals(obj1, obj2);
		}

		//public static int CombineHashCodes(int hashCode1, int hashCode2) {
		//    unchecked {
		//        var hash = 17;
		//        hash = hash * 31 + hashCode1;
		//        hash = hash * 31 + hashCode2;
		//        return hash;
		//    }
		//}

		public static void SetDefaultValues(object obj) {
			ObjectWithDefaultValues.SetDefaults(obj);
		}

		/// <summary>
		/// Converts an object to a byte array
		/// </summary>
		/// <param name="obj">The object to be converted</param>
		/// <returns>A byte array that contains the converted object</returns>
		public static byte[] SerializeToByteArray(object obj) {
			if (obj == null) {
				return new byte[0];
			}

			using (var stream = new MemoryStream()) {
				var formatter = new BinarySerializer();
				formatter.Serialize(stream, obj);
				var bytes = stream.ToArray();
				stream.Flush();
				stream.Close();
				return bytes;
			}
		}

		/// <summary>
		/// Converts a byte array to an object
		/// </summary>
		/// <param name="bytes">The array of bytes to be converted</param>
		/// <returns>An object that represents the byte array</returns>
		public static object DeserializeFromByteArray(byte[] bytes) {
			if (bytes.Length == 0) {
				return null;
			}

			using (var stream = new MemoryStream(bytes)) {
				stream.Position = 0;
				var formatter = new BinarySerializer();
				var obj = formatter.Deserialize(stream);
				stream.Close();
				return obj;
			}
		}

		/// <summary>
		/// Writes a value as an ANSI SQL literal. The database reads the literal, so its text does not depend on the culture of the thread that writes it:
		/// numbers have a decimal point, a hyphen for the minus sign and no grouping, and dates and times are in the Gregorian calendar.
		/// </summary>
		/// <param name="obj">The value. A null and a <see cref="DBNull"/> are NULL.</param>
		/// <returns>The literal. An enum is its number, and a value of a type with no literal of its own is its quoted text.</returns>
		public static string ToSQLString(object obj) {
			if (obj == null || obj == DBNull.Value)
				return "NULL";

			var invariant = CultureInfo.InvariantCulture;
			return obj switch {
				string text => Quote(text),
				char[] characters => Quote(new string(characters)),
				char character => Quote(character.ToString()),
				Guid guid => Quote(guid.ToString().ToUpperInvariant()),
				byte[] bytes => Quote(bytes.ToHexString()),
				DateTime dateTime => Quote(dateTime.ToString("yyyy-MM-dd HH:mm:ss.fff", invariant)),
				DateTimeOffset dateTimeOffset => Quote(dateTimeOffset.ToString("yyyy-MM-dd HH:mm:ss.fffzzz", invariant)),
				DateOnly date => Quote(date.ToString("yyyy-MM-dd", invariant)),
				TimeOnly time => Quote(time.ToString("HH:mm:ss.fff", invariant)),
				bool flag => flag ? "1" : "0",
				byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal => ((IFormattable)obj).ToString(null, invariant),
				Enum => ToSQLString(Convert.ChangeType(obj, Enum.GetUnderlyingType(obj.GetType()), invariant)),
				IFormattable formattable => Quote(formattable.ToString(null, invariant)),
				_ => Quote(obj.ToString())
			};

			string Quote(string text) => "'" + (text ?? string.Empty).EscapeSQL() + "'";
		}

	}
}

