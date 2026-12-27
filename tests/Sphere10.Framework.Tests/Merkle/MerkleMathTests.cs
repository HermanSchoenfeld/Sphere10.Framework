// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sphere10.Framework.NUnit;
namespace Sphere10.Framework.Tests.Merkle;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class MerkleMathTests {

	private static int[] CalculateTreeDimensionsManual(int leafCount) {
		Guard.ArgumentInRange(leafCount, 0, int.MaxValue, nameof(leafCount));

		// Empty tree
		if (leafCount == 0)
			return new int[0];

		var levels = new List<int> { leafCount }; // Level 0
		while (leafCount > 1) {
			var isOdd = leafCount % 2 != 0;
			leafCount >>= 1;
			if (isOdd)
				leafCount++;
			levels.Add(leafCount);
		}

		return levels.ToArray();
	}

	[Test]
	public void IsPerfect() {
		for (var x = 0; x < 31; x++) {
			Assert.That(MerkleMath.IsPerfectTree(MerkleSize.FromLeafCount(1 << x)), Is.True);
			if (x != 1)
				Assert.That(MerkleMath.IsPerfectTree(MerkleSize.FromLeafCount((1 << x) - 1)), Is.False);
		}
	}

	/// <summary>
	/// Checks that the height of a tree is exact around every power of two, where a floating-point logarithm once rounded counts just
	/// above 2^21 and beyond down a level, and that a negative count is refused.
	/// </summary>
	[Test]
	public void CalculateHeight_AroundEveryPowerOfTwo_IsExact() {
		// A count of 2^k leaves needs k + 1 levels, one leaf fewer as many (from k = 2) and one more a level more
		for (var k = 0; k < 63; k++) {
			var power = 1L << k;
			Assert.That(MerkleMath.CalculateHeight(power), Is.EqualTo(k + 1), $"2^{k} leaves");
			Assert.That(MerkleMath.CalculateHeight(power + 1), Is.EqualTo(k + 2), $"2^{k} + 1 leaves");
			if (k >= 2)
				Assert.That(MerkleMath.CalculateHeight(power - 1), Is.EqualTo(k + 1), $"2^{k} - 1 leaves");
		}

		// The largest count needs 64 levels, and a negative count is refused
		Assert.That(MerkleMath.CalculateHeight(long.MaxValue), Is.EqualTo(64));
		Assert.That(() => MerkleMath.CalculateHeight(-1), Throws.TypeOf<ArgumentOutOfRangeException>());
	}

	[Test]
	public void CalculateHeight_Basic() {
		Assert.That(MerkleMath.CalculateHeight(0), Is.EqualTo(0));
		Assert.That(MerkleMath.CalculateHeight(1), Is.EqualTo(1));
		Assert.That(MerkleMath.CalculateHeight(3), Is.EqualTo(3));
		Assert.That(MerkleMath.CalculateHeight(int.MaxValue), Is.EqualTo(32));
	}

	[Test]
	public void CalculateHeight_Consistent() {
		for (var i = 0; i < 32; i++) {
			for (var j = 0; j < 1000; j++) {
				var leafCount = i < 31 ? 1 << i : int.MaxValue;
				if (leafCount - j < 0)
					break;

				var height = MerkleMath.CalculateHeight(leafCount);
				var dims = CalculateTreeDimensionsManual(leafCount);
				Assert.That(height, Is.EqualTo(dims.Length));
			}
		}
	}

	[Test]
	public void CalculateLevelLength_Consistent() {
		for (var i = 0; i < 32; i++) {
			for (var j = 0; j < 1000; j++) {
				var leafCount = i < 31 ? 1 << i : int.MaxValue;

				if (leafCount - j < 0)
					break;

				var dims = CalculateTreeDimensionsManual(leafCount);
				var treeSize = MerkleSize.FromLeafCount(leafCount);
				for (var k = 0; k < dims.Length; k++) {
					Assert.That(MerkleMath.CalculateLevelLength(treeSize.LeafCount, k), Is.EqualTo(dims[k]));
				}
			}
		}
	}

	[Test]
	public void CalculateHeight_Length_RandomSamples() {
		const int NumTests = 10000;

		uint randomInt = int.MaxValue;
		for (var i = 0; i < NumTests; i++) {
			if (randomInt == 0)
				randomInt = 1;
			randomInt = XorShift32.Next(ref randomInt);

			var leafCount = (int)randomInt % int.MaxValue;
			if (leafCount < 0)
				leafCount = -leafCount;

			var dims = CalculateTreeDimensionsManual(leafCount); // note: CalculateTreeDimensions is simple integer based arithmetic
			var treeSize = MerkleSize.FromLeafCount(leafCount);
			Assert.That(MerkleMath.CalculateHeight(leafCount), Is.EqualTo(dims.Length));
			for (var j = 0; j < dims.Length; j++) {
				Assert.That(MerkleMath.CalculateLevelLength(treeSize.LeafCount, j), Is.EqualTo(dims[j]));
			}
		}
	}

	[Test]
	public void CalculateNodeTraits_Single() {
		var size = MerkleSize.FromLeafCount(1);
		Assert.That(size.Height, Is.EqualTo(1));
		var traits = MerkleMath.GetTraits(size, MerkleCoordinate.LeafAt(0));
		AssertEx.HasFlags(MerkleNodeTraits.Root, traits);
		AssertEx.HasFlags(MerkleNodeTraits.Leaf, traits);
		AssertEx.NotHasFlags(MerkleNodeTraits.IsLeftChild, traits);
		AssertEx.NotHasFlags(MerkleNodeTraits.IsRightChild, traits);
		AssertEx.NotHasFlags(MerkleNodeTraits.HasLeftChild, traits);
		AssertEx.NotHasFlags(MerkleNodeTraits.HasRightChild, traits);
	}

	[Test]
	public void CalculateNodeTraits_PerfectTree() {
		// Perfect tree with 2**8 leafs
		var size = MerkleSize.FromLeafCount(1 << 8);
		for (var level = 0; level < size.Height - 1; level++) {
			var lastIndex = MerkleMath.CalculateLevelLength(size.LeafCount, level) - 1;
			for (var i = 0; i <= lastIndex; i++) {
				var nodeTraits = MerkleMath.GetTraits(size, MerkleCoordinate.From(level, i));
				var isEven = i % 2 == 0;
				if (isEven) {
					// left-only child check
					AssertEx.HasFlags(MerkleNodeTraits.IsLeftChild, nodeTraits);
					AssertEx.NotHasFlags(MerkleNodeTraits.IsRightChild, nodeTraits);
				} else {
					// right-only child check
					AssertEx.HasFlags(MerkleNodeTraits.IsRightChild, nodeTraits);
					AssertEx.NotHasFlags(MerkleNodeTraits.IsLeftChild, nodeTraits);
				}

				if (level > 0) {
					// node check
					AssertEx.NotHasFlags(MerkleNodeTraits.Leaf, nodeTraits);
					AssertEx.NotHasFlags(MerkleNodeTraits.Root, nodeTraits);
					AssertEx.HasFlags(MerkleNodeTraits.HasLeftChild, nodeTraits);
					AssertEx.HasFlags(MerkleNodeTraits.HasRightChild, nodeTraits);

				} else {
					// leaf check
					AssertEx.HasFlags(MerkleNodeTraits.Leaf, nodeTraits);
					AssertEx.NotHasFlags(MerkleNodeTraits.Root, nodeTraits);
					AssertEx.NotHasFlags(MerkleNodeTraits.HasLeftChild, nodeTraits);
					AssertEx.NotHasFlags(MerkleNodeTraits.HasRightChild, nodeTraits);
				}
			}
		}

		// Root check
		var rootTraits = MerkleMath.GetTraits(size, MerkleCoordinate.From(size.Height - 1, 0));
		AssertEx.HasFlags(MerkleNodeTraits.Root, rootTraits);
		AssertEx.NotHasFlags(MerkleNodeTraits.IsRightChild, rootTraits);
		AssertEx.NotHasFlags(MerkleNodeTraits.IsLeftChild, rootTraits);
		AssertEx.HasFlags(MerkleNodeTraits.HasLeftChild, rootTraits);
		AssertEx.HasFlags(MerkleNodeTraits.HasRightChild, rootTraits);
	}

	[Test]
	public void CalculateNodeTraits_LargePerfectTree() {
		// Perfect tree with 2**31 leafs
		var size = MerkleSize.FromLeafCount(1 << 30);
		for (var level = 0; level < size.Height - 1; level++) {
			var lastIndex = MerkleMath.CalculateLevelLength(size.LeafCount, level) - 1;
			foreach (var i in new[] { 0, lastIndex }) {
				var nodeTraits = MerkleMath.GetTraits(size, MerkleCoordinate.From(level, i));

				var isEven = i % 2 == 0;
				if (isEven) {
					// left-only child check
					AssertEx.HasFlags(MerkleNodeTraits.IsLeftChild, nodeTraits);
					AssertEx.NotHasFlags(MerkleNodeTraits.IsRightChild, nodeTraits);
				} else {
					// right-only child check
					AssertEx.HasFlags(MerkleNodeTraits.IsRightChild, nodeTraits);
					AssertEx.NotHasFlags(MerkleNodeTraits.IsLeftChild, nodeTraits);
				}

				// parent check
				if (level > 0) {
					AssertEx.NotHasFlags(MerkleNodeTraits.Leaf, nodeTraits);
					AssertEx.HasFlags(MerkleNodeTraits.HasLeftChild, nodeTraits);
					AssertEx.HasFlags(MerkleNodeTraits.HasRightChild, nodeTraits);
				} else {
					AssertEx.HasFlags(MerkleNodeTraits.Leaf, nodeTraits);
					AssertEx.NotHasFlags(MerkleNodeTraits.HasLeftChild, nodeTraits);
					AssertEx.NotHasFlags(MerkleNodeTraits.HasRightChild, nodeTraits);
				}
			}
		}

		// Root check
		var rootTraits = MerkleMath.GetTraits(size, MerkleCoordinate.From(size.Height - 1, 0));
		AssertEx.HasFlags(MerkleNodeTraits.Root, rootTraits);
		AssertEx.NotHasFlags(MerkleNodeTraits.IsRightChild, rootTraits);
		AssertEx.NotHasFlags(MerkleNodeTraits.IsLeftChild, rootTraits);
		AssertEx.HasFlags(MerkleNodeTraits.HasLeftChild, rootTraits);
		AssertEx.HasFlags(MerkleNodeTraits.HasRightChild, rootTraits);
	}

	[Test]
	public void CalculateNodeTraits_Root_1() {
		var size = MerkleSize.FromLeafCount(1);
		//          T
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 0)).HasFlag(MerkleNodeTraits.Root), Is.True);
	}

	[Test]
	public void CalculateNodeTraits_BubbleUp_1() {
		// Perfect tree with 2**31 leafs plus one extra item
		// results in last leaf bubbling up until it becomes right child of root node
		var size = MerkleSize.FromLeafCount((1 << 30) + 1);
		// The right child of the root is at the level below the root, so the bubbling levels end below it
		for (var level = 0; level < size.Height - 2; level++) {
			var nodeCoord = MerkleCoordinate.Last(size, level);
			var nodeTraits = MerkleMath.GetTraits(size, nodeCoord);
			AssertEx.HasFlags(MerkleNodeTraits.BubblesUp, nodeTraits);
			if (level > 0)
				AssertEx.HasFlags(MerkleNodeTraits.BubbledUp, nodeTraits);
			else
				AssertEx.NotHasFlags(MerkleNodeTraits.BubbledUp, nodeTraits);
		}
	}

	[Test]
	public void CalculateNodeTraits_BubbleUp_2() {
		// Perfect tree with 2**31 leafs plus two extra items
		// results in last node of second level bubbling up until it becomes right child of root node
		var size = MerkleSize.FromLeafCount((1 << 30) + 2);
		AssertEx.NotHasFlags(MerkleNodeTraits.BubblesUp, MerkleMath.GetTraits(size, MerkleCoordinate.Last(size, 0)));
		// The right child of the root is at the level below the root, so the bubbling levels end below it
		for (var level = 1; level < size.Height - 2; level++) {
			var nodeCoord = MerkleCoordinate.Last(size, level);
			var nodeTraits = MerkleMath.GetTraits(size, nodeCoord);
			AssertEx.HasFlags(MerkleNodeTraits.BubblesUp, nodeTraits);
			if (level > 1)
				AssertEx.HasFlags(MerkleNodeTraits.BubbledUp, nodeTraits);
			else
				AssertEx.NotHasFlags(MerkleNodeTraits.BubbledUp, nodeTraits);
		}
	}

	[Test]
	public void CalculateNodeTraits_BubbleUp_3() {
		// Perfect tree with 2**31 leafs plus three extra items
		// results in last leaf bubbling up one level, becomes right child of level 2, bubbles up to right child of root

		var size = MerkleSize.FromLeafCount((1 << 30) + 3);

		// Last leaf
		AssertEx.HasFlags(MerkleNodeTraits.BubblesUp, MerkleMath.GetTraits(size, MerkleCoordinate.Last(size, 0)));

		// Last node of level 1
		AssertEx.HasFlags(MerkleNodeTraits.BubbledUp, MerkleMath.GetTraits(size, MerkleCoordinate.Last(size, 1)));
		AssertEx.NotHasFlags(MerkleNodeTraits.BubblesUp, MerkleMath.GetTraits(size, MerkleCoordinate.Last(size, 1)));

		// Last node of level 2 bubbles up to root right child, which is at the level below the root
		for (var level = 2; level < size.Height - 2; level++) {
			var nodeCoord = MerkleCoordinate.Last(size, level);
			var nodeTraits = MerkleMath.GetTraits(size, nodeCoord);
			AssertEx.HasFlags(MerkleNodeTraits.BubblesUp, nodeTraits);
			if (level > 2)
				AssertEx.HasFlags(MerkleNodeTraits.BubbledUp, nodeTraits);
		}
	}

	[Test]
	public void CalculateNodeTraits_BubbleUp_4() {
		// Previous bug: 5 leafs, yet L^1_2 not bubbles up	
		//
		//
		//              o
		//          o       c 
		//      o       o        b
		//    o   o   o   o   a
		var size = MerkleSize.FromLeafCount(5);
		AssertEx.HasFlags(MerkleNodeTraits.BubblesUp, MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 4))); // a
		AssertEx.HasFlags(MerkleNodeTraits.BubblesUp, MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 2))); // b
		AssertEx.HasFlags(MerkleNodeTraits.BubbledUp, MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 2))); // b (bubbled)
		AssertEx.HasFlags(MerkleNodeTraits.BubbledUp, MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 2))); // c
	}

	[Test]
	public void CalculateNodeTraits_Perfect_1() {
		var size = MerkleSize.FromLeafCount(1);

		//          T
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
	}

	[Test]
	public void CalculateNodeTraits_Perfect_4() {
		var size = MerkleSize.FromLeafCount(4);

		//          T
		//      T       T
		//    T   T   T   T     

		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(2, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 2)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
	}

	[Test]
	public void CalculateNodeTraits_Perfect_5() {
		var size = MerkleSize.FromLeafCount(5);
		//                  F
		//          T               F
		//      T       T       F
		//    T   T   T   T   T      

		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(3, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.False);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(2, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(2, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.False);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 2)).HasFlag(MerkleNodeTraits.Perfect), Is.False);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 2)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 3)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 4)).HasFlag(MerkleNodeTraits.Perfect), Is.True);

	}

	[Test]
	public void CalculateNodeTraits_Perfect_6() {
		var size = MerkleSize.FromLeafCount(6);
		//                  F
		//          T               F
		//      T       T       T       
		//    T   T   T   T   T   T         

		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(3, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.False);

		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(2, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(2, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.False);

		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 2)).HasFlag(MerkleNodeTraits.Perfect), Is.True);


		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 2)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 3)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 4)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 5)).HasFlag(MerkleNodeTraits.Perfect), Is.True);

	}

	[Test]
	public void CalculateNodeTraits_Perfect_7() {
		var size = MerkleSize.FromLeafCount(7);
		//                  F
		//          T               F
		//      T       T       T       F
		//    T   T   T   T   T   T   T      

		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(3, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.False);

		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(2, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(2, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.False);

		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 2)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(1, 3)).HasFlag(MerkleNodeTraits.Perfect), Is.False);

		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 0)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 1)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 2)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 3)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 4)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 5)).HasFlag(MerkleNodeTraits.Perfect), Is.True);
		Assert.That(MerkleMath.GetTraits(size, MerkleCoordinate.From(0, 6)).HasFlag(MerkleNodeTraits.Perfect), Is.True);

	}

	[Test]
	public void GetChildren_3() {
		//          a
		//      b       c
		//    d   e   f        

		var a = MerkleCoordinate.From(2, 0);
		var b = MerkleCoordinate.From(1, 0);
		var c = MerkleCoordinate.From(1, 1);
		var d = MerkleCoordinate.From(0, 0);
		var e = MerkleCoordinate.From(0, 1);
		var f = MerkleCoordinate.From(0, 2);

		var size = MerkleSize.FromLeafCount(3);


		var (left, right) = MerkleMath.GetChildren(size, a);
		Assert.That(left, Is.EqualTo(b));
		Assert.That(right, Is.EqualTo(c));

		(left, right) = MerkleMath.GetChildren(size, b);
		Assert.That(left, Is.EqualTo(d));
		Assert.That(right, Is.EqualTo(e));

		(left, right) = MerkleMath.GetChildren(size, c);
		Assert.That(left, Is.EqualTo(f));
		Assert.That(right, Is.EqualTo(MerkleCoordinate.Null));

	}

	[Test]
	public void FromFlatCoordinate() {
		Assert.That(MerkleMath.FromFlatIndex(0), Is.EqualTo(MerkleCoordinate.From(0, 0)));
		Assert.That(MerkleMath.FromFlatIndex(1), Is.EqualTo(MerkleCoordinate.From(0, 1)));
		Assert.That(MerkleMath.FromFlatIndex(2), Is.EqualTo(MerkleCoordinate.From(1, 0)));
		Assert.That(MerkleMath.FromFlatIndex(3), Is.EqualTo(MerkleCoordinate.From(0, 2)));
		Assert.That(MerkleMath.FromFlatIndex(4), Is.EqualTo(MerkleCoordinate.From(0, 3)));
		Assert.That(MerkleMath.FromFlatIndex(5), Is.EqualTo(MerkleCoordinate.From(1, 1)));
		Assert.That(MerkleMath.FromFlatIndex(6), Is.EqualTo(MerkleCoordinate.From(2, 0)));
		Assert.That(MerkleMath.FromFlatIndex(7), Is.EqualTo(MerkleCoordinate.From(0, 4)));
		Assert.That(MerkleMath.FromFlatIndex(8), Is.EqualTo(MerkleCoordinate.From(0, 5)));
		Assert.That(MerkleMath.FromFlatIndex(9), Is.EqualTo(MerkleCoordinate.From(1, 2)));
		Assert.That(MerkleMath.FromFlatIndex(10), Is.EqualTo(MerkleCoordinate.From(0, 6)));
		Assert.That(MerkleMath.FromFlatIndex(11), Is.EqualTo(MerkleCoordinate.From(0, 7)));
		Assert.That(MerkleMath.FromFlatIndex(12), Is.EqualTo(MerkleCoordinate.From(1, 3)));
		Assert.That(MerkleMath.FromFlatIndex(13), Is.EqualTo(MerkleCoordinate.From(2, 1)));
		Assert.That(MerkleMath.FromFlatIndex(14), Is.EqualTo(MerkleCoordinate.From(3, 0)));
	}

	[Test]
	public void ToFlatCoordinate() {
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(0, 0)), Is.EqualTo(0));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(0, 1)), Is.EqualTo(1));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(1, 0)), Is.EqualTo(2));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(0, 2)), Is.EqualTo(3));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(0, 3)), Is.EqualTo(4));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(1, 1)), Is.EqualTo(5));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(2, 0)), Is.EqualTo(6));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(0, 4)), Is.EqualTo(7));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(0, 5)), Is.EqualTo(8));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(1, 2)), Is.EqualTo(9));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(0, 6)), Is.EqualTo(10));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(0, 7)), Is.EqualTo(11));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(1, 3)), Is.EqualTo(12));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(2, 1)), Is.EqualTo(13));
		Assert.That(MerkleMath.ToFlatIndex(MerkleCoordinate.From(3, 0)), Is.EqualTo(14));
	}

	[Test]
	public void FlatCoordinate_Consistency() {
		const ulong Max = 100000;
		for (var i = 0UL; i < Max; i++) {
			var coord = MerkleMath.FromFlatIndex(i);
			var result = MerkleMath.ToFlatIndex(coord);
			Assert.That(result, Is.EqualTo(i));
		}
	}

	[Test]
	public void FlatCoordinate_Uniqueness() {
		const ulong Max = 100000;
		var set = new HashSet<MerkleCoordinate>();
		for (var i = 0UL; i < Max; i++) {
			var coord = MerkleMath.FromFlatIndex(i);
			Assert.That(set.Contains(coord), Is.False);
			set.Add(coord);
		}
	}

	#region Nodes Outside The Tree

	/// <summary>
	/// Checks, for every tree of up to 33 leaves, that the nodes of the tree are exactly the coordinates on its levels, with level lengths
	/// worked out here by halving.
	/// </summary>
	[Test]
	public void ContainsNode_AnyCoordinate_IsTrueOnlyWithinTheLevels() {
		for (var leafCount = 0; leafCount <= 33; leafCount++) {
			// Work out the length of each level without the tree maths
			var size = MerkleSize.FromLeafCount(leafCount);
			var levels = CalculateTreeDimensionsManual(leafCount);

			// Ask for every coordinate up to two levels above the root and two indexes past the leaves
			for (var level = 0; level < levels.Length + 2; level++) {
				for (var index = 0; index < leafCount + 2; index++) {
					var expected = level < levels.Length && index < levels[level];
					Assert.That(MerkleMath.ContainsNode(size, MerkleCoordinate.From(level, index)), Is.EqualTo(expected),
						$"Level {level}, index {index} of {leafCount} leaves");
				}
			}

			// The null coordinate is a node of no tree
			Assert.That(MerkleMath.ContainsNode(size, MerkleCoordinate.Null), Is.False, $"The null coordinate of {leafCount} leaves");
		}
	}

	/// <summary>
	/// Checks, for every node of every tree of up to 33 leaves, that the path to the root climbs one level at a time and ends at the root,
	/// and that the existence proof path stays within the tree.
	/// </summary>
	[Test]
	public void ProofPaths_EveryNodeOfTree_StayWithinTheTree() {
		for (var leafCount = 1; leafCount <= 33; leafCount++) {
			var size = MerkleSize.FromLeafCount(leafCount);
			var levels = CalculateTreeDimensionsManual(leafCount);
			for (var level = 0; level < levels.Length; level++) {
				for (var index = 0; index < levels[level]; index++) {
					// Walk from the node to the root
					var node = MerkleCoordinate.From(level, index);
					var pathToRoot = MerkleMath.CalculatePathToRoot(size, node, false).ToArray();
					Assert.That(pathToRoot, Has.Length.EqualTo(levels.Length - level), $"Level {level}, index {index} of {leafCount} leaves");
					for (var step = 0; step < pathToRoot.Length; step++)
						Assert.That(pathToRoot[step], Is.EqualTo(MerkleCoordinate.From(level + step, index >> step)));

					// The logical path and the proof path name only nodes of the tree, one for a level at most
					var logicalPath = MerkleMath.CalculatePathToRoot(size, node, true).ToArray();
					var proofPath = MerkleMath.CalculateExistenceProofPath(size, node).ToArray();
					Assert.That(logicalPath[0], Is.EqualTo(node));
					Assert.That(logicalPath[^1], Is.EqualTo(MerkleCoordinate.Root(size)));
					Assert.That(logicalPath.All(step => MerkleMath.ContainsNode(size, step)), Is.True);
					Assert.That(proofPath.All(step => MerkleMath.ContainsNode(size, step)), Is.True);
					Assert.That(proofPath, Has.Length.LessThan(levels.Length));
				}
			}
		}
	}

	/// <summary>
	/// Checks that a path is refused at the call for a coordinate outside the tree, from which the walk up would never reach the root. The
	/// paths are not enumerated here, so a path that is only refused when read fails this test and does not hang it.
	/// </summary>
	[Test]
	public void ProofPaths_NodeOutsideTree_Throw([Values(0, 1, 2, 3, 5, 8, 13)] int leafCount) {
		// Take the first leaves past the tree, far ones, the first levels above the root and the null coordinate
		var size = MerkleSize.FromLeafCount(leafCount);
		var outside = new List<MerkleCoordinate> {
			MerkleCoordinate.LeafAt(leafCount),
			MerkleCoordinate.LeafAt(leafCount + 1),
			MerkleCoordinate.LeafAt(leafCount * 2 + 7),
			MerkleCoordinate.LeafAt(1 << 20),
			MerkleCoordinate.From(size.Height, 0),
			MerkleCoordinate.From(size.Height + 3, 0),
			MerkleCoordinate.Null
		};

		// One index past the end of each level is outside too
		var levels = CalculateTreeDimensionsManual(leafCount);
		for (var level = 0; level < levels.Length; level++)
			outside.Add(MerkleCoordinate.From(level, levels[level]));

		// Ask for each path without reading it
		foreach (var node in outside) {
			Assert.That(MerkleMath.ContainsNode(size, node), Is.False, $"{node} counts as a node of {leafCount} leaves");
			Assert.That(() => MerkleMath.CalculatePathToRoot(size, node, false), Throws.ArgumentException, $"Path to the root from {node}");
			Assert.That(() => MerkleMath.CalculatePathToRoot(size, node, true), Throws.ArgumentException, $"Logical path to the root from {node}");
			Assert.That(() => MerkleMath.CalculateExistenceProofPath(size, node), Throws.ArgumentException, $"Existence proof path from {node}");
		}
	}

	#endregion

}
