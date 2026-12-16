// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Category("StorageIntegration")]
public class StreamMappedHashMerkleSetTests : SetTestsBase {
	private const int DefaultClusterDataSize = 32;

	/// <summary>Verifies that a stored set opened with auto-load is loaded by its constructor and can be changed.</summary>
	[Test]
	public void AutoLoadOpensAStoredSet([Values] bool suppliedHasher) {
		// Store two items and close the set
		using var stream = new MemoryStream();
		byte[] root;
		using (var stored = OpenSet(stream, suppliedHasher, false)) {
			if (stored.RequiresLoad)
				stored.Load();
			stored.Add("alpha");
			stored.Add("beta");
			root = stored.MerkleTree.Root;
		}

		// Without auto-load the caller loads the set
		using (var unloaded = OpenSet(stream, suppliedHasher, false))
			Assert.That(unloaded.RequiresLoad, Is.True);

		// With it the items and their root are there at once, and the set accepts another item
		using var loaded = OpenSet(stream, suppliedHasher, true);
		Assert.That(loaded.RequiresLoad, Is.False);
		Assert.That(loaded, Is.EquivalentTo(new[] { "alpha", "beta" }));
		Assert.That(loaded.MerkleTree.Root, Is.EqualTo(root));
		Assert.That(loaded.Add("gamma"), Is.True);
		Assert.That(loaded, Is.EquivalentTo(new[] { "alpha", "beta", "gamma" }));
	}

	protected override IDisposable CreateSet<TValue>(IEqualityComparer<TValue> comparer, out ISet<TValue> set) {
		var serializer = ItemSerializer<TValue>.Default;
		var stream = new MemoryStream();
		var merkleSet = new StreamMappedMerkleHashSet<TValue>(stream, DefaultClusterDataSize, serializer, CHF.SHA2_256, comparer);
		if (merkleSet.RequiresLoad)
			merkleSet.Load();
		set = merkleSet;
		return stream;
	}

	// Opens a set of texts through the constructor that takes a hasher, or through the one that creates it
	private static StreamMappedMerkleHashSet<string> OpenSet(Stream stream, bool suppliedHasher, bool autoLoad) {
		// Both hash an item alike
		var serializer = ItemSerializer<string>.Default;
		return suppliedHasher
			? new StreamMappedMerkleHashSet<string>(
				stream,
				DefaultClusterDataSize,
				serializer,
				new ItemDigestor<string>(CHF.SHA2_256, serializer, Sphere10FrameworkDefaults.Endianness),
				CHF.SHA2_256,
				autoLoad: autoLoad
			)
			: new StreamMappedMerkleHashSet<string>(stream, DefaultClusterDataSize, serializer, autoLoad: autoLoad);
	}
}

