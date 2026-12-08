// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Text;
using Sphere10.Framework;
using XmlSerializer = Sphere10.Framework.Data.XmlSerializer;

namespace Tools;

/// <summary>
/// XML helpers: object serialization, which forwards to <see cref="XmlSerializer"/>, and a check for XML files.
/// </summary>
public class Xml {
	/// <summary>The .NET serializer of each type, created on first use.</summary>
	public static ICache<Type, System.Xml.Serialization.XmlSerializer> CachedSerializers => XmlSerializer.CachedSerializers;

	/// <inheritdoc cref="XmlSerializer.ReadFromString{T}(string)"/>
	public static T ReadFromString<T>(string stringValue) => XmlSerializer.ReadFromString<T>(stringValue);

	/// <inheritdoc cref="XmlSerializer.ReadFromString(Type, string)"/>
	public static object ReadFromString(Type type, string stringValue) => XmlSerializer.ReadFromString(type, stringValue);

	/// <inheritdoc cref="XmlSerializer.ReadFromFile{T}(string)"/>
	public static T ReadFromFile<T>(string filename) => XmlSerializer.ReadFromFile<T>(filename);

	/// <inheritdoc cref="XmlSerializer.ReadFromFile{T}(string, Encoding)"/>
	public static T ReadFromFile<T>(string filename, Encoding encoding) => XmlSerializer.ReadFromFile<T>(filename, encoding);

	/// <inheritdoc cref="XmlSerializer.ReadFromFile(Type, string)"/>
	public static object ReadFromFile(Type type, string filename) => XmlSerializer.ReadFromFile(type, filename);

	/// <inheritdoc cref="XmlSerializer.ReadFromFile(Type, string, Encoding)"/>
	public static object ReadFromFile(Type type, string filename, Encoding encoding) => XmlSerializer.ReadFromFile(type, filename, encoding);

	/// <inheritdoc cref="XmlSerializer.Read{T}(TextReader)"/>
	public static T Read<T>(TextReader reader) => XmlSerializer.Read<T>(reader);

	/// <inheritdoc cref="XmlSerializer.Read(Type, TextReader)"/>
	public static object Read(Type type, TextReader reader) => XmlSerializer.Read(type, reader);

	/// <inheritdoc cref="XmlSerializer.WriteToString{T}(T)"/>
	public static string WriteToString<T>(T obj) => XmlSerializer.WriteToString(obj);

	/// <inheritdoc cref="XmlSerializer.WriteToString{T}(T, Encoding)"/>
	public static string WriteToString<T>(T obj, Encoding encoding) => XmlSerializer.WriteToString(obj, encoding);

	/// <inheritdoc cref="XmlSerializer.WriteToFile{T}(string, T, FileMode)"/>
	public static void WriteToFile<T>(string filename, T obj, FileMode fileMode = FileMode.Create) => XmlSerializer.WriteToFile(filename, obj, fileMode);

	/// <inheritdoc cref="XmlSerializer.WriteToFile{T}(string, T, Encoding, FileMode, string)"/>
	public static void WriteToFile<T>(string filename, T obj, Encoding encoding, FileMode fileMode = FileMode.Create, string xmlNamespace = null)
		=> XmlSerializer.WriteToFile(filename, obj, encoding, fileMode, xmlNamespace);

	/// <inheritdoc cref="XmlSerializer.Write{T}(T, Encoding, TextWriter)"/>
	public static void Write<T>(T obj, Encoding encoding, TextWriter writer) => XmlSerializer.Write(obj, encoding, writer);

	/// <inheritdoc cref="XmlSerializer.DeepWriteToString{T}(T)"/>
	public static string DeepWriteToString<T>(T obj) => XmlSerializer.DeepWriteToString(obj);

	/// <inheritdoc cref="XmlSerializer.DeepWriteToFile{T}(string, T)"/>
	public static void DeepWriteToFile<T>(string filename, T obj) => XmlSerializer.DeepWriteToFile(filename, obj);

	/// <inheritdoc cref="XmlSerializer.DeepReadFromFile{T}(string)"/>
	public static T DeepReadFromFile<T>(string filename) => XmlSerializer.DeepReadFromFile<T>(filename);

	/// <summary>Whether a file's first non-blank line is an XML declaration.</summary>
	public static bool IsXmlFile(string file) {
		// Skip blank lines, then look for the declaration.
		using var stream = new FileStream(file, FileMode.Open, FileAccess.Read);
		using var reader = new StreamReader(stream);
		string text;
		do {
			text = reader.ReadLine();
		} while (text.Trim() == string.Empty);
		return text.Trim().StartsWith("<?xml");
	}
}
