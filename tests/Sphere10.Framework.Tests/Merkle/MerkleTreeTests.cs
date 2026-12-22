// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using System.Linq;
using System.Text;
using Sphere10.Framework;
namespace Sphere10.Framework.Tests.Merkle;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class MerkleTreeTests {

	[Test]
	public void NullRoot(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat, MerkleTreeImpl.Long)]
		MerkleTreeImpl impl) {
		var tree = CreateMerkleTree(impl, chf);
		Assert.That(tree.Size, Is.EqualTo(MerkleSize.FromLeafCount(0)));
		Assert.That(tree.Root, Is.EqualTo(null));
	}

	[Test]
	public void NullRootAfterClear(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat, MerkleTreeImpl.Long)]
		MerkleTreeImpl impl) {
		var rng = new Random(31337);
		var tree = CreateMerkleTree(impl, chf);
		var data = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), 1)[0];
		tree.Leafs.Add(data);
		Assert.That(tree.Root, Is.Not.Null);

		tree.Leafs.Clear();
		Assert.That(tree.Leafs.Count, Is.EqualTo(0));
		Assert.That(tree.Root, Is.EqualTo(null));
	}

	[Test]
	public void SingleRoot(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat, MerkleTreeImpl.Long)]
		MerkleTreeImpl impl) {
		var rng = new Random(31337);
		var tree = CreateMerkleTree(impl, chf);
		var data = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), 1)[0];
		tree.Leafs.Add(data);
		Assert.That(tree.Root, Is.EqualTo(data));
	}

	[Test]
	public void PastRoots(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat)]
		MerkleTreeImpl impl) {
		const int Items = 1000;
		var rng = new Random(31337);
		var tree = CreateMerkleTree(impl, chf);
		var roots = new List<byte[]>();

		for (var i = 0; i < Items; i++) {
			tree.Leafs.Add(rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), 1)[0]);
			roots.Add(tree.Root);
		}

		for (var i = 0; i < Items; i++) {
			Assert.That(tree.CalculateOldRoot(i + 1), Is.EqualTo(roots[i]));
		}
	}

	[Test]
	public void Update_1(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat)]
		MerkleTreeImpl impl) {
		var tree = CreateMerkleTree(impl, chf);
		var rng = new Random(31337);
		// add item
		tree.Leafs.Add(Hashers.Hash(chf, rng.NextBytes(100)));
		Assert.That(tree.Root, Is.EqualTo(tree.Leafs[0]));

		// update it
		var datum = Hashers.Hash(chf, rng.NextBytes(100));
		tree.Leafs.Update(0, datum);
		Assert.That(tree.Leafs[0], Is.EqualTo(datum));
		Assert.That(tree.Root, Is.EqualTo(datum));
	}

	[Test]
	public void ExistenceProof_2(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat)]
		MerkleTreeImpl impl) {
		var elems = new[] { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z" };
		var elemsHash = elems.Select(Encoding.ASCII.GetBytes).Select(x => Hashers.Hash(chf, x)).ToArray();
		var tree = CreateMerkleTree(impl, chf);

		foreach (var elem in elemsHash) {
			tree.Leafs.Add(elem);
			for (var i = 0; i < tree.Leafs.Count; i++) {
				var proof = tree.GenerateExistenceProof(i).ToArray();
				Assert.That(MerkleMath.VerifyExistenceProof(chf, tree.Root, tree.Size, i, elemsHash[i], proof), Is.True);
			}
		}

	}
	[Test]
	public void ConsistencyProof(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat)]
		MerkleTreeImpl impl,
		[Values(0, 1, 11, 55)] int leafCount) {
		var rng = new Random(31337);
		var elems = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), leafCount);

		for (var i = 0; i < elems.Length; i++) {
			var oldTree = CreateMerkleTree(impl, chf);
			oldTree.Leafs.AddRange(elems.Take(i));

			// Add ranges of all combinations
			for (var j = i + 1; j < elems.Length; j++) {
				// duplicate old tree
				var newTree = CreateMerkleTree(impl, chf);
				newTree.Leafs.AddRange(oldTree.Leafs);

				// Add new (j-i) items
				newTree.Leafs.AddRange(elems.Skip(i).Take(j - i));

				var consistencyProof = newTree.GenerateConsistencyProof(i);
				var verifyProof = MerkleMath.VerifyConsistencyProof(chf, oldTree.Root, i, newTree.Root, i + (j - i), consistencyProof);

				Assert.That(verifyProof, Is.True);
			}
		}
	}

	[Test]
	public void ContainsProof_Range(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat)]
		MerkleTreeImpl impl,
		[Values(0, 1, 11, 33)] int leafCount) {
		var rng = new Random(31337);
		var elems = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), leafCount);

		var tree = CreateMerkleTree(impl, chf);
		tree.Leafs.AddRange(elems.Take(leafCount));

		for (var i = 0; i < leafCount; i++) {
			// Add ranges of all combinations
			for (var j = i; j < leafCount; j++) {
				var leafs = tree.Leafs.Skip(i).Take(j - i).ToArray();
				var proof = tree.GenerateContainsProof(i, j - i);
				var verify = MerkleMath.VerifyContainsProof(chf, tree.Root, tree.Size, i, leafs, proof);

				Assert.That(verify, Is.True);
			}
		}
	}

	[Test]
	public void ContainsProof_Random(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat)]
		MerkleTreeImpl impl,
		[Values(0, 1, 11, 33)] int leafCount) {
		const int Samples = 100;
		var rng = new Random(31337);
		var elems = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), leafCount);

		var tree = CreateMerkleTree(impl, chf);
		tree.Leafs.AddRange(elems.Take(leafCount));

		for (var i = 0; i < Samples; i++) {
			var indices = Enumerable.Range(0, rng.Next(0, leafCount)).Select(x => (long)rng.Next(0, leafCount)).Distinct().ToArray();
			var leafs = indices.Select(i => elems[i]).ToArray();
			var proof = tree.GenerateContainsProof(indices);
			var verify = MerkleMath.VerifyContainsProof(chf, tree.Root, tree.Size, indices.Zip(leafs, Tuple.Create), proof);
			Assert.That(verify, Is.True);
		}
	}

	[Test]
	public void UpdateProof_Range(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat)]
		MerkleTreeImpl impl,
		[Values(0, 1, 11, 33)] int leafCount) {
		var rng = new Random(31337);
		var elems = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), leafCount);

		var oldTree = CreateMerkleTree(impl, chf);
		oldTree.Leafs.AddRange(elems);

		for (var i = 0; i < elems.Length; i++) {
			// update ranges of all combinations
			for (var j = i; j < elems.Length; j++) {
				// duplicate old tree
				var newTree = CreateMerkleTree(impl, chf);
				newTree.Leafs.AddRange(oldTree.Leafs);

				// update j-i items
				var updatedItems = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), j - i);
				newTree.Leafs.UpdateRange(i, updatedItems);
				var newRoot = newTree.Root;

				var updateProof = oldTree.GenerateUpdateProof(i, j - i);
				var verifyProof = MerkleMath.VerifyUpdateProof(chf, oldTree.Root, oldTree.Size, newRoot, i, updatedItems, updateProof);

				Assert.That(verifyProof, Is.True);
			}
		}
	}

	[Test]
	public void UpdateProof_Random(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat)]
		MerkleTreeImpl impl,
		[Values(0, 1, 11, 33)] int leafCount) {
		const int Samples = 100;
		var rng = new Random(31337);
		var elems = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), leafCount);

		var oldTree = CreateMerkleTree(impl, chf);
		oldTree.Leafs.AddRange(elems);

		for (var i = 0; i < Samples; i++) {
			var indices = Enumerable.Range(0, rng.Next(0, leafCount)).Select(x => (long)rng.Next(0, leafCount)).Distinct().ToArray();
			var oldLeafs = indices.Select(i => elems[i]).ToArray();
			var newLeafs = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), oldLeafs.Length);

			// duplicate old tree
			var newTree = CreateMerkleTree(impl, chf, oldTree.Leafs);
			indices.Zip(newLeafs).ForEach(x => newTree.Leafs.Update(x.Item1, x.Item2));

			// Gen proof
			var updateProof = oldTree.GenerateUpdateProof(indices);
			var verifyProof = MerkleMath.VerifyUpdateProof(chf, oldTree.Root, oldTree.Size, newTree.Root, indices.Zip(newLeafs), updateProof);
			Assert.That(verifyProof, Is.True);
		}
	}

	[Test]
	public void AppendProof(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat, MerkleTreeImpl.Long)]
		MerkleTreeImpl impl,
		[Values(0, 1, 11, 33, 1000)] int leafCount,
		[Values(0, 1, 11, 33, 1000)] int appendSize) {

		var rng = new Random(31337);
		var elems = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), leafCount);

		var oldTree = CreateMerkleTree(impl, chf);
		oldTree.Leafs.AddRange(elems);

		// duplicate old tree
		var newTree = CreateMerkleTree(impl, chf, oldTree.Leafs);
		var newLeafs = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), appendSize);
		newTree.Leafs.AddRange(newLeafs);

		// Gen proof
		var appendProof = oldTree.GenerateAppendProof();
		var verifyProof = MerkleMath.VerifyAppendProof(chf, oldTree.Root, newTree.Root, oldTree.Size, newLeafs, appendProof);
		Assert.That(verifyProof, Is.True);
	}

	[Test]
	public void DeleteProof(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(MerkleTreeImpl.Simple, MerkleTreeImpl.Flat)]
		MerkleTreeImpl impl,
		[Values(0, 1, 2, 11, 33, 1000)] int leafCount) {

		var rng = new Random(31337);
		var elems = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), leafCount);

		var oldTree = CreateMerkleTree(impl, chf);
		oldTree.Leafs.AddRange(elems);

		for (var i = 0; i < leafCount; i++) {
			// duplicate old tree
			var newTree = CreateMerkleTree(impl, chf, oldTree.Leafs);

			// Gen proof
			var deleteProof = oldTree.GenerateDeleteProof(i);
			newTree.Leafs.RemoveRange(newTree.Leafs.Count - i, i);
			var verifyProof = MerkleMath.VerifyDeleteProof(chf, oldTree.Root, leafCount, newTree.Root, i, deleteProof);
			Assert.That(verifyProof, Is.True);
		}

	}


	[Test]
	public void EnsureComputed_NonPowerOfTwo_DoesNotThrow(
		[Values(CHF.SHA2_256)] CHF chf,
		[Values(3, 5, 6, 7, 9, 10, 13, 17)] int leafCount) {
		// Regression: FlatMerkleTree.EnsureComputed() used the imperfect virtual root coordinate
		// for non-power-of-2 leaf counts, whose flat index exceeded the internal dirty-nodes BitArray.
		// EnsureComputed is called by ToBytes(). The Root property uses GetValue() which correctly
		// handles imperfect nodes on-the-fly and does NOT trigger this bug.
		var rng = new Random(31337);
		var reference = new SimpleMerkleTree(chf);
		var tree = new FlatMerkleTree(chf);
		for (var i = 0; i < leafCount; i++) {
			var leaf = rng.NextByteArrays(Hashers.GetDigestSizeBytes(chf), 1)[0];
			tree.Leafs.Add(leaf);
			reference.Leafs.Add(leaf);
		}
		// ToBytes() calls EnsureComputed() — the exact code path that was broken
		Assert.That(() => tree.ToBytes(), Throws.Nothing);
		Assert.That(tree.ToBytes().Length, Is.GreaterThan(0));
		// Verify root is still correct
		Assert.That(tree.Root, Is.EqualTo(reference.Root));
	}

	/// <summary>
	/// Checks that a simple tree gives the value of every node on its levels, and refuses an index past the end of a level or a level past
	/// the root by naming the part of the coordinate that is out of range.
	/// </summary>
	[Test]
	public void GetValue_CoordinateOutsideSimpleTree_ThrowsForThePartOutOfRange([Values(1, 2, 3, 5, 8, 13)] int leafCount) {
		// Build the tree
		var rng = new Random(31337);
		var tree = new SimpleMerkleTree(CHF.SHA2_256);
		tree.Leafs.AddRange(rng.NextByteArrays(Hashers.GetDigestSizeBytes(CHF.SHA2_256), leafCount));

		// Read every level up to its end, then one index beyond it
		for (var level = 0; level < tree.Size.Height; level++) {
			var levelLength = MerkleMath.CalculateLevelLength(leafCount, level);
			Assert.That(tree.GetValue(MerkleCoordinate.From(level, levelLength - 1)).Length, Is.EqualTo(32), $"Last node of level {level}");
			foreach (var index in new[] { levelLength, levelLength + 1, leafCount + 100 }) {
				var coordinate = MerkleCoordinate.From(level, index);
				Assert.That(
					() => tree.GetValue(coordinate).Length,
					Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo(nameof(MerkleCoordinate.Index)),
					$"Index {index} of level {level}");
			}
		}

		// Read a level beyond the root
		Assert.That(
			() => tree.GetValue(MerkleCoordinate.From(tree.Size.Height, 0)).Length,
			Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo(nameof(MerkleCoordinate.Level)));
	}

	private IDynamicMerkleTree CreateReferenceTree(CHF chf, IEnumerable<byte[]> leafs = null)
		=> CreateMerkleTree(MerkleTreeImpl.Simple, chf);


	private IDynamicMerkleTree CreateMerkleTree(MerkleTreeImpl impl, CHF chf, IEnumerable<byte[]> leafs = null) {
		switch (impl) {
			case MerkleTreeImpl.Simple:
				return new SimpleMerkleTree(chf, leafs);
			case MerkleTreeImpl.Flat:
				return new FlatMerkleTree(chf, leafs);
			case MerkleTreeImpl.Long:
				return new LongMerkleTree(chf, leafs);
			case MerkleTreeImpl.Adapter:
				throw new NotImplementedException();
			default:
				throw new ArgumentOutOfRangeException(nameof(impl), impl, null);
		}
	}


	public enum MerkleTreeImpl {
		Simple,
		Flat,
		Long,
		Adapter
	}
}

