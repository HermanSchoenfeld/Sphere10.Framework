// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using NUnit.Framework;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Sphere10.Framework;
namespace Sphere10.Framework.Tests.Merkle;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class MerkleProofTests {

	[Test]
	public void ExistenceProof() {
		var elems = new[] { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z" };
		var tree = new SimpleMerkleTree(CHF.ConcatBytes);

		foreach (var elem in elems) {
			tree.Leafs.Add(Encoding.ASCII.GetBytes(elem));
			for (var i = 0; i < tree.Leafs.Count; i++) {
				var proof = tree.GenerateExistenceProof(i).ToArray();
				var verify = MerkleMath.VerifyExistenceProof(tree.HashAlgorithm, tree.Root, tree.Size, i, Encoding.ASCII.GetBytes(elems[i]), proof);
				Assert.That(verify, Is.True);
			}
		}

		// Verify last proof items 
		var lastProof = tree.GenerateExistenceProof(tree.Leafs.Count - 1).ToArray();
		Assert.That(lastProof.Length, Is.EqualTo(3));
		Assert.That(Encoding.ASCII.GetBytes("Y"), Is.EqualTo(lastProof[0]));
		Assert.That(Encoding.ASCII.GetBytes("QRSTUVWX"), Is.EqualTo(lastProof[1]));
		Assert.That(Encoding.ASCII.GetBytes("ABCDEFGHIJKLMNOP"), Is.EqualTo(lastProof[2]));
	}


	[Test]
	public void ConsistencyProof([Values(CHF.ConcatBytes, CHF.SHA2_256)] CHF chf) {
		var elems = new[] { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z" };


		for (var i = 0; i < elems.Length; i++) {
			var oldTree = new SimpleMerkleTree(chf);
			oldTree.Leafs.AddRange(elems.Take(i).Select(Encoding.ASCII.GetBytes));

			for (var j = i + 1; j < elems.Length; j++) {
				// Copy old tree
				var newTree = new SimpleMerkleTree(chf);
				newTree.Leafs.AddRange(oldTree.Leafs);

				// Add new item
				newTree.Leafs.AddRange(elems.Skip(i).Take(j - i).Select(Encoding.ASCII.GetBytes));

				var consistencyProof = newTree.GenerateConsistencyProof(i);
				var verifyProof = MerkleMath.VerifyConsistencyProof(chf, oldTree.Root, i, newTree.Root, i + (j - i), consistencyProof);

				Assert.That(verifyProof, Is.True);
			}

		}
	}

	[Test]
	public void UpdateProof_Single([Values(CHF.SHA2_256)] CHF chf) {
		var elems = new[] { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z" };

		var tree = new SimpleMerkleTree(chf);
		var stringHasher = new ActionHasher<string>( s => Hashers.Hash(chf,  Encoding.ASCII.GetBytes(s)), Hashers.GetDigestSizeBytes(chf));

		tree.Leafs.AddRange(elems.Select(stringHasher.Hash));

		var oldRoot = tree.Root;
		var proof = MerkleMath.GenerateUpdateProof(tree, new [] { 0L }, out var flags).ToArray();
		tree.Leafs.Update(0, stringHasher.Hash("A1"));


		var result = MerkleMath.VerifyUpdateProof(chf, oldRoot, tree.Size, tree.Root, new [] { Tuple.Create (0L, tree.Leafs[0]) }, proof);

		Assert.That(result, Is.True);
	}

	[Test]
	public void UpdateProof_Adjacent([Values(CHF.SHA2_256)] CHF chf) {
		var elems = new[] { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z" };

		var tree = new SimpleMerkleTree(chf);
		var stringHasher = new ActionHasher<string>( s => Hashers.Hash(chf,  Encoding.ASCII.GetBytes(s)), Hashers.GetDigestSizeBytes(chf));

		tree.Leafs.AddRange(elems.Select(stringHasher.Hash));

		var oldRoot = tree.Root;
		var proof = MerkleMath.GenerateUpdateProof(tree, new [] { 0L, 1 }, out var flags).ToArray();
		tree.Leafs.Update(0, stringHasher.Hash("A1"));
		tree.Leafs.Update(1, stringHasher.Hash("B2"));
		

		var result = MerkleMath.VerifyUpdateProof(chf, oldRoot, tree.Size, tree.Root, new [] { Tuple.Create (0L, tree.Leafs[0]), Tuple.Create (1L, tree.Leafs[1]) }, proof);

		Assert.That(result, Is.True);
	}


	[Test]
	public void UpdateProof_Complex_AllPermutations([Values(CHF.SHA2_256)] CHF chf, [Values(0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12)] int leafCount) {
		var rng = new Random(31337);
		var stringHasher = new ActionHasher<string>(s => Hashers.Hash(chf, Encoding.ASCII.GetBytes(s)), Hashers.GetDigestSizeBytes(chf));

		var originalLeafs = Enumerable.Range(0, leafCount).Select(_ => rng.NextString(10)).Select(stringHasher.Hash).ToArray();
		var modifiedLeafs = originalLeafs.Select(x => "_" + x + "!").ToArray();

		for(var updatedLeafCount = 0; updatedLeafCount <= leafCount; updatedLeafCount++) {
			foreach(var updatedLeafIndices in Tools.Maths.IterateIndexPermutationsMemoryEfficiently(leafCount, updatedLeafCount)) {
				var tree = new SimpleMerkleTree(chf);
				tree.Leafs.AddRange(originalLeafs);	

				// generate the proof (before tree updated)
				var proof = tree.GenerateUpdateProof(updatedLeafIndices).ToArray();
				var oldRoot = tree.Root;
				
				// update tree 
				foreach(var updatedIndex in updatedLeafIndices) {
					tree.Leafs.Update(updatedIndex, stringHasher.Hash( modifiedLeafs[updatedIndex]));
				}

				// verify update proof
				var result = MerkleMath.VerifyUpdateProof(chf, oldRoot, tree.Size, tree.Root, updatedLeafIndices.Select(x => Tuple.Create(x, tree.Leafs[x])), proof); 

				Assert.That(result, Is.True);
			}

		}


	}

	#region Leaves Outside The Tree

	/// <summary>The longest that a verification for a leaf outside the tree may take before its test fails.</summary>
	private static readonly TimeSpan VerificationTimeLimit = TimeSpan.FromSeconds(30);

	/// <summary>
	/// Checks that no existence proof verifies for a leaf past the end of the tree, for a level above its root or for the null coordinate,
	/// with a proof or with an empty one. Verification runs under a time limit, because it once never returned for such a coordinate.
	/// </summary>
	[Test]
	public async Task ExistenceProof_NodeOutsideTree_DoesNotVerify([Values(CHF.ConcatBytes, CHF.SHA2_256)] CHF chf, [Values(1, 2, 3, 5, 8, 13)] int leafCount) {
		// Prove the last leaf of a tree
		var tree = BuildTree(chf, leafCount);
		var root = tree.Root;
		var last = leafCount - 1;
		var proof = tree.GenerateExistenceProof(last).ToArray();
		Assert.That(MerkleMath.VerifyExistenceProof(chf, root, tree.Size, last, tree.Leafs[last], proof), Is.True, "The proof of the last leaf did not verify");

		// Verify the same leaf hash and proof at coordinates outside the tree
		var outside = new[] {
			MerkleCoordinate.LeafAt(leafCount),
			MerkleCoordinate.LeafAt(leafCount + 1),
			MerkleCoordinate.LeafAt(leafCount * 2 + 7),
			MerkleCoordinate.LeafAt(1 << 20),
			MerkleCoordinate.From(tree.Size.Height, 0),
			MerkleCoordinate.From(tree.Size.Height + 3, 0)
		};
		foreach (var node in outside) {
			var verified = await Task.Run(() => MerkleMath.VerifyExistenceProof(chf, root, tree.Size, node, tree.Leafs[last], proof)).WaitAsync(VerificationTimeLimit);
			Assert.That(verified, Is.False, $"The proof verified at {node} of {leafCount} leaves");
		}

		// The null coordinate is outside the tree too, so neither a proof nor an empty one verifies at it
		foreach (var nullProof in new[] { new[] { tree.Leafs[0] }, Array.Empty<byte[]>() }) {
			var nullVerified = await Task.Run(() => MerkleMath.VerifyExistenceProof(chf, root, tree.Size, MerkleCoordinate.Null, tree.Leafs[last], nullProof))
				.WaitAsync(VerificationTimeLimit);
			Assert.That(nullVerified, Is.False, $"A proof of {nullProof.Length} hashes verified at the null coordinate of {leafCount} leaves");
		}
	}

	/// <summary>
	/// Checks that an existence proof cannot be generated for a leaf past the end of the tree. Generation runs under a time limit, because
	/// it once never returned for such a leaf.
	/// </summary>
	[Test]
	public async Task ExistenceProof_LeafOutsideTree_IsNotGenerated([Values(1, 2, 3, 5, 8, 13)] int leafCount) {
		var tree = BuildTree(CHF.SHA2_256, leafCount);
		foreach (var index in new[] { leafCount, leafCount + 1, leafCount * 2 + 7, 1 << 20 }) {
			// Generate the proof and keep what it throws
			Exception thrown = null;
			try {
				await Task.Run(() => MerkleMath.GenerateExistenceProof(tree, MerkleCoordinate.LeafAt(index), out _)).WaitAsync(VerificationTimeLimit);
			} catch (Exception error) {
				thrown = error;
			}
			Assert.That(thrown, Is.InstanceOf<ArgumentException>(), $"A proof for leaf {index} of {leafCount} leaves");
		}
	}

	/// <summary>
	/// Checks that no contains proof verifies when one of its leaves is before the start or past the end of the tree, for a set of leaves
	/// and for a range of them. Verification runs under a time limit, because it once never returned for a leaf past the end.
	/// </summary>
	[Test]
	public async Task ContainsProof_LeafOutsideTree_DoesNotVerify([Values(1, 2, 3, 5, 8, 13)] int leafCount) {
		// Prove that the last leaf is contained
		var chf = CHF.SHA2_256;
		var tree = BuildTree(chf, leafCount);
		var root = tree.Root;
		var last = leafCount - 1;
		var proof = MerkleMath.GenerateContainsProof(tree, new[] { (long)last }, out _);
		Assert.That(MerkleMath.VerifyContainsProof(chf, root, tree.Size, new[] { Tuple.Create((long)last, tree.Leafs[last]) }, proof), Is.True,
			"The proof of the last leaf did not verify");

		// Verify the same leaf and proof at indexes outside the tree, alone and after the last leaf
		foreach (var index in new long[] { -1, leafCount, leafCount + 1, leafCount * 2 + 7, 1 << 20 }) {
			var alone = new[] { Tuple.Create(index, tree.Leafs[last]) };
			var afterLast = new[] { Tuple.Create((long)last, tree.Leafs[last]), Tuple.Create(index, tree.Leafs[last]) };
			Assert.That(await Task.Run(() => MerkleMath.VerifyContainsProof(chf, root, tree.Size, alone, proof)).WaitAsync(VerificationTimeLimit), Is.False,
				$"The proof verified for leaf {index} of {leafCount} leaves");
			Assert.That(await Task.Run(() => MerkleMath.VerifyContainsProof(chf, root, tree.Size, afterLast, proof)).WaitAsync(VerificationTimeLimit), Is.False,
				$"The proof verified for the last leaf with leaf {index} of {leafCount} leaves");
		}

		// Verify a range of two leaves that starts at the last leaf and so runs past the end
		var range = new[] { tree.Leafs[last], tree.Leafs[last] };
		Assert.That(await Task.Run(() => MerkleMath.VerifyContainsProof(chf, root, tree.Size, last, range, proof)).WaitAsync(VerificationTimeLimit), Is.False,
			"The proof verified for a range past the end");
	}

	/// <summary>
	/// Checks that no update proof verifies when one of its leaves is before the start or past the end of the tree. Verification runs
	/// under a time limit, because it once never returned for a leaf past the end.
	/// </summary>
	[Test]
	public async Task UpdateProof_LeafOutsideTree_DoesNotVerify([Values(1, 2, 3, 5, 8, 13)] int leafCount) {
		// Prove an update of the last leaf
		var chf = CHF.SHA2_256;
		var tree = BuildTree(chf, leafCount);
		var oldRoot = tree.Root;
		var last = leafCount - 1;
		var proof = MerkleMath.GenerateUpdateProof(tree, new[] { (long)last }, out _);
		var updated = Hashers.Hash(chf, Encoding.ASCII.GetBytes("updated"));
		tree.Leafs.Update(last, updated);
		var newRoot = tree.Root;
		Assert.That(MerkleMath.VerifyUpdateProof(chf, oldRoot, tree.Size, newRoot, new[] { Tuple.Create((long)last, updated) }, proof), Is.True,
			"The proof of the update did not verify");

		// Verify the same update and proof at indexes outside the tree
		foreach (var index in new long[] { -1, leafCount, leafCount + 1, leafCount * 2 + 7, 1 << 20 }) {
			var leafs = new[] { Tuple.Create(index, updated) };
			Assert.That(await Task.Run(() => MerkleMath.VerifyUpdateProof(chf, oldRoot, tree.Size, newRoot, leafs, proof)).WaitAsync(VerificationTimeLimit), Is.False,
				$"The proof verified for leaf {index} of {leafCount} leaves");
		}
	}

	#endregion

	/// <summary>Builds a tree whose leaves are the hashes of the numbers from zero up to the leaf count.</summary>
	private static SimpleMerkleTree BuildTree(CHF chf, int leafCount) {
		var tree = new SimpleMerkleTree(chf);
		tree.Leafs.AddRange(Enumerable.Range(0, leafCount).Select(number => Hashers.Hash(CHF.SHA2_256, EndianBitConverter.Little.GetBytes(number))));
		return tree;
	}

}
