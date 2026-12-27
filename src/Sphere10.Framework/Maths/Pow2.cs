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
using System.Numerics;

namespace Sphere10.Framework;

public static class Pow2 {

	/// <summary>
	/// Partitions a number into distinct powers of two, largest first, and gives back their exponents. A number below one has none.
	/// </summary>
	public static IEnumerable<int> CalculatePow2Partition(long number) {
		// Take the largest power of two in what is left until nothing is left, with an integer logarithm
		while (number >= 1) {
			var exponent = BitOperations.Log2((ulong)number);
			yield return exponent;

			number -= 1L << exponent;
		}
	}

	public static void Reduce(IList<int> exponents) {
		var finished = false;
		restart:
		while (!finished) {
			for (var i = exponents.Count - 1; i > 0; i--) {
				var lexp = exponents[i - 1];
				var rexp = exponents[i];
				if (lexp < rexp) {
					exponents.Swap(i - 1, i);
					goto restart;
				}
				if (lexp == rexp) {
					exponents[i - 1]++;
					exponents.RemoveAt(i);
					goto restart;
				}

			}
			finished = true;
		}
	}

	/// <summary>
	/// Adds a leaf node to a set of sub-roots.
	/// </summary>
	public static IEnumerable<int> AddOne(IEnumerable<int> pow2Partition) {
		var exponents = new List<int>(pow2Partition);
		var newExponent = 0;
		while (true) {
			if (exponents.Count == 0 || exponents[^1] > newExponent) {
				exponents.Add(newExponent);
				break;
			}
			newExponent = exponents[^1] + 1;
			exponents.RemoveAt(^1);
		}
		return exponents;
	}

	/// <summary>
	/// Adds a leaf node to a set of sub-roots.
	/// </summary>
	public static IEnumerable<int> Add(IEnumerable<int> left, IEnumerable<int> right) {
		var exponents = new List<int>();
		exponents.AddRange(left);
		exponents.AddRange(right);
		Reduce(exponents);
		return exponents;
	}

	/// <summary>
	/// Adds a leaf node to a set of sub-roots.
	/// </summary>
	public static IEnumerable<int> Mul(IEnumerable<int> left, IEnumerable<int> right) {
		var exponents = new List<int>();
		exponents.AddRange(left.SelectMany(x => right, (x, y) => x + y));
		Reduce(exponents);
		return exponents;
	}
}

