// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Text;
using System.Xml.Serialization;
using NUnit.Framework;
using XmlSerializer = Sphere10.Framework.Data.XmlSerializer;

namespace Sphere10.Framework.Data.Tests;

/// <summary>Plain and deep XML serialization through <see cref="XmlSerializer"/>, and <c>Tools.Xml</c> forwarding to it.</summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class XmlSerializerTests {
	/// <summary>An object written as text reads back equal, in the namespace its root declares.</summary>
	[Test]
	public void TextRoundTripsInTheRootNamespace() {
		// The written text carries the root's namespace as its default and reads back to the same values.
		var record = new Record { Name = "Fixture", Count = 42 };
		var xml = XmlSerializer.WriteToString(record);
		Assert.That(xml, Does.Contain("xmlns=\"urn:fixture\"").And.Contain("encoding=\"utf-8\""));
		var read = XmlSerializer.ReadFromString<Record>(xml);
		Assert.That((read.Name, read.Count), Is.EqualTo(("Fixture", 42)));
		Assert.That(XmlSerializer.ReadFromString(typeof(Record), xml), Is.TypeOf<Record>());
	}

	/// <summary>An object written to a file reads back equal, plainly and deeply.</summary>
	[Test]
	public void FilesRoundTripPlainlyAndDeeply() {
		// Each form is written to its own file and read back.
		var record = new Record { Name = "File Fixture", Count = 7 };
		var plain = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xml");
		var deep = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xml");
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => {
			File.Delete(plain);
			File.Delete(deep);
		});
		XmlSerializer.WriteToFile(plain, record, Encoding.Unicode);
		Assert.That(XmlSerializer.ReadFromFile<Record>(plain).Name, Is.EqualTo("File Fixture"));
		Assert.That(Tools.Xml.IsXmlFile(plain), Is.True);
		XmlSerializer.DeepWriteToFile(deep, record);
		Assert.That(XmlSerializer.DeepReadFromFile<Record>(deep).Count, Is.EqualTo(7));
	}

	/// <summary><c>Tools.Xml</c> writes and reads exactly what <see cref="XmlSerializer"/> does, through the same serializer cache.</summary>
	[Test]
	public void ToolsXmlForwardsToTheSerializer() {
		// The tool's text, its reading and its cache are the serializer's.
		var record = new Record { Name = "Forwarded", Count = 3 };
		Assert.That(Tools.Xml.WriteToString(record), Is.EqualTo(XmlSerializer.WriteToString(record)));
		Assert.That(Tools.Xml.ReadFromString<Record>(XmlSerializer.WriteToString(record)).Name, Is.EqualTo("Forwarded"));
		Assert.That(Tools.Xml.DeepWriteToString(record), Is.EqualTo(XmlSerializer.DeepWriteToString(record)));
		Assert.That(Tools.Xml.CachedSerializers, Is.SameAs(XmlSerializer.CachedSerializers));
	}

	#region Inner Types

	/// <summary>A record with a namespaced root.</summary>
	[XmlRoot("Record", Namespace = "urn:fixture")]
	public class Record {
		/// <summary>The record's name.</summary>
		public string Name { get; set; }

		/// <summary>The record's count.</summary>
		public int Count { get; set; }
	}

	#endregion
}
