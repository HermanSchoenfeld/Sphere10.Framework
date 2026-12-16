// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Tests that a stream-mapped dictionary or hash set opened as read-only can be read and refuses every change at once, and that
/// one opened without that argument can still be changed.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class ReadOnlyStreamMappedDictionaryTests {
	private const int ClusterSize = 256;

	/// <summary>Verifies that a dictionary opened as read-only still answers every kind of read.</summary>
	[Test]
	public void ReadOnlyDictionaryCanBeRead([Values] Implementation implementation) {
		// The dictionary is stored by a writable one
		using var stream = StoredItems(implementation);
		using var dictionary = Open(stream, implementation, true);
		Assert.That(dictionary.IsReadOnly, Is.True);
		Assert.That(dictionary.Count, Is.EqualTo(2));
		Assert.That(dictionary[1], Is.EqualTo("one"));
		Assert.That(dictionary.ContainsKey(3), Is.False);
		Assert.That(dictionary.Select(item => item.Key), Is.EquivalentTo(new[] { 1L, 2L }));
		Assert.That(dictionary.Values, Is.EquivalentTo(new[] { "one", "two" }));
	}

	/// <summary>Verifies that every member that changes a dictionary throws on a read-only one and leaves the items as they were.</summary>
	[Test]
	public void ReadOnlyDictionaryRefusesEveryChange([Values] Implementation implementation, [Values] Change change) {
		// The refusal does not depend on whether the key exists
		using var stream = StoredItems(implementation);
		using var dictionary = Open(stream, implementation, true);
		Assert.That(() => Apply(dictionary, change), Throws.InstanceOf<NotSupportedException>().With.Message.Contains("read-only"));
		Assert.That(dictionary, Is.EquivalentTo(new Dictionary<long, string> { [1] = "one", [2] = "two" }));
	}

	/// <summary>Verifies that the same members work on a dictionary that is not opened as read-only.</summary>
	[Test]
	public void WritableDictionaryAcceptsEveryChange([Values] Implementation implementation, [Values] Change change) {
		// A change that is refused here would make the read-only test prove nothing
		using var stream = StoredItems(implementation);
		using var dictionary = Open(stream, implementation, false);
		Assert.That(dictionary.IsReadOnly, Is.False);
		Assert.That(() => Apply(dictionary, change), Throws.Nothing);
	}

	/// <summary>Verifies that the Merkle-ized dictionary passes the argument on to the dictionary it wraps.</summary>
	[Test]
	public void ReadOnlyMerkleDictionaryRefusesChanges() {
		// Store one item
		using var stream = new MemoryStream();
		byte[] root;
		using (var stored = new StreamMappedMerkleDictionary<long, string>(stream, ClusterSize, PrimitiveSerializer<long>.Instance, autoLoad: true)) {
			stored.Add(1, "one");
			root = stored.MerkleTree.Root;
		}

		// The read-only dictionary has the stored root and keeps it
		using var dictionary = new StreamMappedMerkleDictionary<long, string>(stream, ClusterSize, PrimitiveSerializer<long>.Instance, readOnly: true, autoLoad: true);
		Assert.That(dictionary.IsReadOnly, Is.True);
		Assert.That(() => dictionary.Add(2, "two"), Throws.InstanceOf<NotSupportedException>());
		Assert.That(() => dictionary.RemoveAt(0), Throws.InstanceOf<NotSupportedException>());
		Assert.That(dictionary.Count, Is.EqualTo(1));
		Assert.That(dictionary.MerkleTree.Root, Is.EqualTo(root));
	}

	/// <summary>Verifies that a file opened with read access refuses a change when it is made and not only when it is committed.</summary>
	[Test]
	public void FileOpenedForReadingRefusesChangesToTheDictionary([Values] bool readOnly) {
		// Commit one item
		using var folder = new TemporaryFolder();
		using (var stored = OpenFile(FileAccessMode.Default)) {
			stored.Add(1, "one");
			stored.Commit();
		}

		// The access mode decides whether the next item is accepted
		using var dictionary = OpenFile(readOnly ? FileAccessMode.Read | FileAccessMode.AutoLoad : FileAccessMode.Default);
		Assert.That(dictionary.IsReadOnly, Is.EqualTo(readOnly));
		Assert.That(dictionary[1], Is.EqualTo("one"));
		Assert.That(() => dictionary.Add(2, "two"), readOnly ? Throws.InstanceOf<NotSupportedException>() : Throws.Nothing);
		Assert.That(dictionary.Count, Is.EqualTo(readOnly ? 1 : 2));

		TransactionalDictionary<long, string> OpenFile(FileAccessMode mode)
			=> new(folder.Descriptor, PrimitiveSerializer<long>.Instance, accessMode: mode);
	}

	/// <summary>Verifies that a hash set on a file opened with read access refuses an item it has as well as one it lacks.</summary>
	[Test]
	public void FileOpenedForReadingRefusesChangesToTheHashSet() {
		// Commit one item
		using var folder = new TemporaryFolder();
		using (var stored = OpenFile(FileAccessMode.Default)) {
			stored.Add("one");
			stored.Commit();
		}

		// A writable set answers an item it already has, or a missing one to remove, with false
		using var set = OpenFile(FileAccessMode.Read | FileAccessMode.AutoLoad);
		Assert.That(set.IsReadOnly, Is.True);
		Assert.That(() => set.Add("one"), Throws.InstanceOf<NotSupportedException>());
		Assert.That(() => set.Add("two"), Throws.InstanceOf<NotSupportedException>());
		Assert.That(() => set.Remove("one"), Throws.InstanceOf<NotSupportedException>());
		Assert.That(() => set.Remove("two"), Throws.InstanceOf<NotSupportedException>());
		Assert.That(() => set.Clear(), Throws.InstanceOf<NotSupportedException>());
		Assert.That(set, Is.EquivalentTo(new[] { "one" }));

		TransactionalHashSet<string> OpenFile(FileAccessMode mode)
			=> new(folder.Descriptor, ItemSerializer<string>.Default, accessMode: mode);
	}

	#region Auxiliary methods

	// Returns a stream that holds a dictionary of two items
	private static MemoryStream StoredItems(Implementation implementation) {
		// The stream stays open when the dictionary is closed
		var stream = new MemoryStream();
		using var dictionary = Open(stream, implementation, false);
		dictionary.Add(1, "one");
		dictionary.Add(2, "two");
		return stream;
	}

	// Opens the dictionary of a stream through the factory, which is where the argument enters
	private static IStreamMappedDictionary<long, string> Open(Stream stream, Implementation implementation, bool readOnly)
		=> StreamMappedFactory.CreateDictionary(
			stream,
			PrimitiveSerializer<long>.Instance,
			ItemSerializer<string>.Default,
			new ItemDigestor<long>(CHF.SHA2_256, PrimitiveSerializer<long>.Instance),
			null,
			null,
			ClusterSize,
			readOnly: readOnly,
			autoLoad: true,
			implementation: implementation == Implementation.KeyValuePairs
				? StreamMappedDictionaryImplementation.KeyValueListBased
				: StreamMappedDictionaryImplementation.ConstantLengthKeyBased
		);

	// Makes one change through the member that the value names
	private static void Apply(IStreamMappedDictionary<long, string> dictionary, Change change) {
		// Some members belong to the classes and not to the interface
		var concrete = (DictionaryBase<long, string>)dictionary;
		switch (change) {
			case Change.Add:
				dictionary.Add(3, "three");
				break;
			case Change.AddPair:
				dictionary.Add(new KeyValuePair<long, string>(3, "three"));
				break;
			case Change.Update:
				concrete.Update(1, "changed");
				break;
			case Change.SetExisting:
				dictionary[1] = "changed";
				break;
			case Change.SetNew:
				dictionary[3] = "three";
				break;
			case Change.Remove:
				dictionary.Remove(1);
				break;
			case Change.RemoveMissing:
				dictionary.Remove(3);
				break;
			case Change.RemovePair:
				dictionary.Remove(new KeyValuePair<long, string>(1, "one"));
				break;
			case Change.RemoveMissingPair:
				dictionary.Remove(new KeyValuePair<long, string>(1, "other"));
				break;
			case Change.RemoveAt:
				dictionary.RemoveAt(0);
				break;
			case Change.Clear:
				dictionary.Clear();
				break;
			case Change.Shrink when dictionary is StreamMappedDictionary<long, string> pairs:
				pairs.Shrink();
				break;
			case Change.Shrink:
				((StreamMappedDictionaryCLK<long, string>)dictionary).Shrink();
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(change), change, null);
		}
	}

	#endregion

	#region Inner Types

	/// <summary>The two classes that the factory creates a dictionary with.</summary>
	public enum Implementation {

		/// <summary>The dictionary that stores each key with its value.</summary>
		KeyValuePairs,

		/// <summary>The dictionary that stores keys of constant length beside the values.</summary>
		ConstantLengthKeys
	}

	/// <summary>The members that change a dictionary.</summary>
	public enum Change {

		/// <summary>Adds a new key and its value.</summary>
		Add,

		/// <summary>Adds a new pair.</summary>
		AddPair,

		/// <summary>Updates the value of a key.</summary>
		Update,

		/// <summary>Sets the value of a key that exists through the indexer.</summary>
		SetExisting,

		/// <summary>Sets the value of a new key through the indexer.</summary>
		SetNew,

		/// <summary>Removes a key.</summary>
		Remove,

		/// <summary>Removes a key that does not exist.</summary>
		RemoveMissing,

		/// <summary>Removes a pair.</summary>
		RemovePair,

		/// <summary>Removes a pair whose key has another value.</summary>
		RemoveMissingPair,

		/// <summary>Removes the item of a slot.</summary>
		RemoveAt,

		/// <summary>Removes every item.</summary>
		Clear,

		/// <summary>Deletes the unused slots.</summary>
		Shrink
	}

	/// <summary>A folder with the file of one test and the pages of its transaction, which is deleted with the test.</summary>
	private sealed class TemporaryFolder : IDisposable {
		private readonly string _path = Tools.FileSystem.GetTempEmptyDirectory(true);

		/// <summary>Describes the file in the folder.</summary>
		public Sphere10FrameworkFileDescriptor Descriptor => Sphere10FrameworkFileDescriptor.From(Path.Combine(_path, "app.db"), _path);

		/// <summary>Deletes the folder.</summary>
		public void Dispose() => Tools.FileSystem.DeleteDirectory(_path);
	}

	#endregion
}
