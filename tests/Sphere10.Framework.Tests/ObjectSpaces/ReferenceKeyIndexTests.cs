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
using NUnit.Framework;

namespace Sphere10.Framework.Tests.ObjectSpaces;

/// <summary>
/// Holds an index whose key is a member of a class type with fixed-size fields. Its serializer writes a discriminator byte before the fields and a
/// null as that byte alone, so the key has no constant size and the index is one over checksums.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class ReferenceKeyIndexTests {
	/// <summary>The serializer of a class with fixed-size fields does not report a constant size.</summary>
	[Test]
	public void SerializerOfAFixedFieldClassIsNotConstantSize() {
		// The factory wraps the fields' serializer in a reference serializer
		using var space = CreateBuilder().UseMemoryStream().Build();
		Assert.That(space.Serializers.GetSerializer(typeof(Stamp)).IsConstantSize, Is.False);
	}

	/// <summary>A unique index over such a member finds its records before and after the space is opened again.</summary>
	[Test]
	public void UniqueIndexOverAFixedFieldClassFindsItsRecords([Values] bool fileBacked) {
		// Each storage kind gets a store of its own
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var memory = new MemoryStream();
		var builder = CreateBuilder();
		if (fileBacked)
			builder.UseFile(Path.Combine(folder, "space.dat")).AutoLoad();
		else
			builder.UseMemoryStream(memory);

		// Enough records to split the index's tree
		using (var space = builder.Build()) {
			for (var id = 0; id < 100; id++)
				space.Save(new Record { Id = id, Mark = new Stamp { Major = id, Minor = id * 2 } });
			Assert.That(space.Get((Record record) => record.Mark, new Stamp { Major = 42, Minor = 84 }).Id, Is.EqualTo(42));
			Assert.That(() => space.Save(new Record { Id = 1000, Mark = new Stamp { Major = 42, Minor = 84 } }), Throws.InvalidOperationException);
			if (space is FileObjectSpace file)
				file.Commit();
			else
				space.Flush();
		}

		// The same definition reads the index that it wrote
		using var reopened = builder.Build();
		Assert.That(reopened.GetAll<Record>().Count(), Is.EqualTo(100));
		Assert.That(reopened.Get((Record record) => record.Mark, new Stamp { Major = 77, Minor = 154 }).Id, Is.EqualTo(77));
	}

	// Builds a space of records with an identifier and a unique index over the class-typed member
	private static ObjectSpaceBuilder CreateBuilder()
		=> new ObjectSpaceBuilder()
			.AddDimension<Record>(true)
				.WithIdentifier(record => record.Id)
				.WithUniqueIndexOn(record => record.Mark)
				.Done();

	/// <summary>A record that is found by its mark.</summary>
	public class Record {
		/// <summary>The identifier of the record.</summary>
		public long Id { get; set; }

		/// <summary>The key of the unique index, of a class type.</summary>
		public Stamp Mark { get; set; }
	}

	/// <summary>A key of two fixed-size fields that compares by value.</summary>
	public sealed class Stamp : IEquatable<Stamp> {
		/// <summary>The first field.</summary>
		public int Major { get; set; }

		/// <summary>The second field.</summary>
		public int Minor { get; set; }

		/// <summary>Whether both fields are equal.</summary>
		public bool Equals(Stamp other) => other is not null && Major == other.Major && Minor == other.Minor;

		/// <summary>Whether the other object is a stamp with equal fields.</summary>
		public override bool Equals(object obj) => Equals(obj as Stamp);

		/// <summary>A hash of both fields.</summary>
		public override int GetHashCode() => HashCode.Combine(Major, Minor);
	}
}
