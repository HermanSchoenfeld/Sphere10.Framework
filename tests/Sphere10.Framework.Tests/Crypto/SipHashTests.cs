// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Hashes the reference inputs of SipHash-2-4 with <see cref="SIPHASH_2_4"/>, and refuses a key that is not 16 bytes.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class SipHashTests {

	/// <summary>
	/// Hashes the first bytes counting up from zero under the key 00 to 0F to the 64-bit outputs of the reference implementation, which cover an empty input,
	/// a partial block, a whole block and a whole block followed by a partial one.
	/// </summary>
	[TestCase(0, 0x726fdb47dd0e0e31UL)]
	[TestCase(1, 0x74f839c593dc67fdUL)]
	[TestCase(8, 0x93f5f5799a932462UL)]
	[TestCase(15, 0xa129ca6149be45e5UL)]
	public void HashesTheReferenceInputs(int length, ulong expected) {
		// The reference key and input both count up from zero
		var key = Enumerable.Range(0, SIPHASH_2_4.KeySize).Select(i => (byte)i).ToArray();
		var input = Enumerable.Range(0, length).Select(i => (byte)i).ToArray();

		// The hash is the reference output
		Assert.That(SIPHASH_2_4.Execute(key, input), Is.EqualTo(expected));
	}

	/// <summary>Hashes the same input differently under different keys.</summary>
	[Test]
	public void DifferentKeysGiveDifferentHashes() {
		// Two keys differ in their last bit
		var key = new byte[SIPHASH_2_4.KeySize];
		var otherKey = new byte[SIPHASH_2_4.KeySize];
		otherKey[^1] = 1;
		var input = "signature"u8.ToArray();

		// The hashes differ
		Assert.That(SIPHASH_2_4.Execute(key, input), Is.Not.EqualTo(SIPHASH_2_4.Execute(otherKey, input)));
	}

	/// <summary>Refuses a key that is not 16 bytes.</summary>
	[Test]
	public void KeyOfAnotherSizeIsRefused() {
		// A key one byte short is refused
		Assert.That(() => SIPHASH_2_4.Execute(new byte[SIPHASH_2_4.KeySize - 1], []), Throws.ArgumentException);
	}
}
