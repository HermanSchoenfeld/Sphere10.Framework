// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class Pow2Tests {

	/// <summary>
	/// Checks that a number partitions into the powers of two of its set bits, largest first, around every power of two, where a
	/// floating-point logarithm once dropped the last term of counts just above 2^21 and beyond.
	/// </summary>
	[Test]
	public void CalculatePow2Partition_AroundEveryPowerOfTwo_GivesTheSetBitsLargestFirst() {
		// Partition one below, at and one above each power of two
		for (var k = 0; k < 63; k++) {
			var power = 1L << k;
			foreach (var number in new[] { power - 1, power, power + 1 })
				Assert.That(Pow2.CalculatePow2Partition(number), Is.EqualTo(SetBitsLargestFirst(number)), $"Partition of {number}");
		}

		// Partition the largest number, whose 63 bits are all set
		Assert.That(Pow2.CalculatePow2Partition(long.MaxValue), Is.EqualTo(Enumerable.Range(0, 63).Reverse()));
	}

	/// <summary>Checks that random numbers partition into the powers of two of their set bits, which add up to the number.</summary>
	[Test]
	public void CalculatePow2Partition_RandomNumbers_SumToTheNumber() {
		// Partition random numbers and add the terms back up
		var random = new Random(31337);
		for (var sample = 0; sample < 1000; sample++) {
			var number = random.NextInt64(1, long.MaxValue);
			var exponents = Pow2.CalculatePow2Partition(number).ToArray();
			Assert.That(exponents, Is.EqualTo(SetBitsLargestFirst(number)), $"Partition of {number}");
			Assert.That(exponents.Sum(exponent => 1L << exponent), Is.EqualTo(number), $"Sum for {number}");
		}
	}

	/// <summary>Checks that zero and negative numbers have no terms.</summary>
	[TestCase(0L)]
	[TestCase(-1L)]
	[TestCase(long.MinValue)]
	public void CalculatePow2Partition_NumberBelowOne_IsEmpty(long number) => Assert.That(Pow2.CalculatePow2Partition(number), Is.Empty);

	private static IEnumerable<int> SetBitsLargestFirst(long number) => Enumerable.Range(0, 63).Reverse().Where(bit => (number >> bit & 1) == 1);

}
