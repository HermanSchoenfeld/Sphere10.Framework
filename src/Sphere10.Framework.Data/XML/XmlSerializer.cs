// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using DotNetXmlSerializer = System.Xml.Serialization.XmlSerializer;

namespace Sphere10.Framework.Data;

/// <summary>
/// Reads and writes objects as XML to strings, files and text readers or writers: plainly through .NET's
/// <see cref="DotNetXmlSerializer"/> with one cached serializer per type, or deeply through <see cref="XmlDeepSerializer"/> and
/// <see cref="XmlDeepDeserializer"/> for object graphs the plain serializer cannot handle.
/// </summary>
/// <remarks><c>Tools.Xml</c> forwards to these methods.</remarks>
public static class XmlSerializer {
	/// <summary>The .NET serializer of each type, created on first use.</summary>
	public static readonly ICache<Type, DotNetXmlSerializer> CachedSerializers = new ActionCache<Type, DotNetXmlSerializer>(type => new DotNetXmlSerializer(type));

	/// <summary>Reads an object of type <typeparamref name="T"/> from XML text.</summary>
	public static T ReadFromString<T>(string stringValue) => (T)ReadFromString(typeof(T), stringValue);

	/// <summary>Reads an object of a type from XML text.</summary>
	public static object ReadFromString(Type type, string stringValue) {
		// The text is read through the type's cached serializer.
		using var reader = new StringReader(stringValue);
		return Read(type, reader);
	}

	/// <summary>Reads an object of type <typeparamref name="T"/> from an XML file, UTF-16 unless the file's byte order mark says otherwise.</summary>
	public static T ReadFromFile<T>(string filename) => ReadFromFile<T>(filename, Encoding.Unicode);

	/// <summary>Reads an object of type <typeparamref name="T"/> from an XML file in an encoding.</summary>
	public static T ReadFromFile<T>(string filename, Encoding encoding) => (T)ReadFromFile(typeof(T), filename, encoding);

	/// <summary>Reads an object of a type from an XML file, UTF-16 unless the file's byte order mark says otherwise.</summary>
	public static object ReadFromFile(Type type, string filename) => ReadFromFile(type, filename, Encoding.Unicode);

	/// <summary>Reads an object of a type from an XML file in an encoding.</summary>
	public static object ReadFromFile(Type type, string filename, Encoding encoding) {
		// The file is read through the type's cached serializer.
		using var stream = new FileStream(filename, FileMode.Open);
		using var reader = new StreamReader(stream, encoding);
		return Read(type, reader);
	}

	/// <summary>Reads an object of type <typeparamref name="T"/> in XML form from a text reader.</summary>
	public static T Read<T>(TextReader reader) => (T)Read(typeof(T), reader);

	/// <summary>Reads an object of a type in XML form from a text reader.</summary>
	public static object Read(Type type, TextReader reader) => CachedSerializers[type].Deserialize(reader);

	/// <summary>Writes an object as UTF-8 XML text.</summary>
	public static string WriteToString<T>(T obj) => WriteToString(obj, Encoding.UTF8);

	/// <summary>Writes an object as XML text whose declaration names an encoding.</summary>
	public static string WriteToString<T>(T obj, Encoding encoding) {
		// The writer reports the encoding, so the declaration names it.
		using var writer = new StringWriterEx(encoding);
		Write(obj, encoding, writer);
		return writer.ToString();
	}

	/// <summary>Writes an object to a UTF-8 XML file.</summary>
	public static void WriteToFile<T>(string filename, T obj, FileMode fileMode = FileMode.Create) => WriteToFile(filename, obj, Encoding.UTF8, fileMode);

	/// <summary>Writes an object to an XML file in an encoding.</summary>
	/// <param name="xmlNamespace">Not used: the namespace comes from the type's <see cref="XmlRootAttribute"/>.</param>
	public static void WriteToFile<T>(string filename, T obj, Encoding encoding, FileMode fileMode = FileMode.Create, string xmlNamespace = null) {
		// The file is opened in the requested mode and written in the requested encoding.
		using var stream = new FileStream(filename, fileMode);
		using var writer = new StreamWriter(stream, encoding);
		Write(obj, encoding, writer);
	}

	/// <summary>Writes an object as indented XML to a text writer, in the namespace of its type's <see cref="XmlRootAttribute"/> if it declares one.</summary>
	public static void Write<T>(T obj, Encoding encoding, TextWriter writer) {
		// Validate the arguments.
		Guard.ArgumentNotNull(obj, nameof(obj));
		Guard.ArgumentNotNull(encoding, nameof(encoding));
		Guard.ArgumentNotNull(writer, nameof(writer));

		// Write with the root's namespace as the default, so that no other prefixes are declared.
		using var xmlWriter = XmlWriter.Create(writer, new XmlWriterSettings { Indent = true, Encoding = encoding });
		var xmlRoot = obj.GetType().GetCustomAttributesOfType<XmlRootAttribute>(true).FirstOrDefault();
		var xmlns = xmlRoot != null && !string.IsNullOrWhiteSpace(xmlRoot.Namespace) ? new XmlQualifiedName("", xmlRoot.Namespace) : XmlQualifiedName.Empty;
		CachedSerializers[obj.GetType()].Serialize(xmlWriter, obj, new XmlSerializerNamespaces(new[] { xmlns }));
	}

	/// <summary>Writes an object graph as XML text through <see cref="XmlDeepSerializer"/>.</summary>
	public static string DeepWriteToString<T>(T obj) {
		// The deep serializer writes the whole graph with its type information.
		using var serializer = new XmlDeepSerializer();
		using var text = new StringWriter();
		serializer.Serialize(obj, text);
		return text.ToString();
	}

	/// <summary>Writes an object graph to an XML file through <see cref="XmlDeepSerializer"/>.</summary>
	public static void DeepWriteToFile<T>(string filename, T obj) {
		// The deep serializer writes the whole graph with its type information.
		using var serializer = new XmlDeepSerializer();
		serializer.Serialize(obj, filename);
	}

	/// <summary>Reads an object graph written by <see cref="DeepWriteToFile{T}"/> from an XML file.</summary>
	public static T DeepReadFromFile<T>(string filename) {
		// The deep deserializer rebuilds the graph from the type information it wrote.
		using var deserializer = new XmlDeepDeserializer();
		return (T)deserializer.Deserialize(filename);
	}
}
