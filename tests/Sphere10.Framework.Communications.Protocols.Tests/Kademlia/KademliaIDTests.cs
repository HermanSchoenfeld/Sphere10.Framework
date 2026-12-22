// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>Tests the byte order, ordering, distance and prefix arithmetic of <see cref="KademliaID"/>.</summary>
[TestFixture]
public class KademliaIDTests {

	/// <summary>Bit 0 is the most significant bit of byte 0, and the bytes and digits read back unchanged.</summary>
	[Test]
	public void BytesAreBigEndian() {
		// Twenty distinct bytes come back in order
		var bytes = Enumerable.Range(1, KademliaID.ByteLength).Select(x => (byte)x).ToArray();
		var id = new KademliaID(bytes);
		Assert.That(id.ToByteArray(), Is.EqualTo(bytes));
		Assert.That(KademliaID.Parse(id.ToString()), Is.EqualTo(id));

		// The first and last bits sit at the two ends of the bytes
		Assert.That(default(KademliaID).WithBitSet(0).ToByteArray()[0], Is.EqualTo(0x80));
		Assert.That(default(KademliaID).WithBitSet(159).ToByteArray()[19], Is.EqualTo(0x01));
		Assert.That(KademliaID.FromBigInteger(BigInteger.One << 159), Is.EqualTo(default(KademliaID).WithBitSet(0)));
	}

	/// <summary>Identifiers order, XOR and convert as the unsigned integers they are.</summary>
	[Test]
	public void ArithmeticMatchesBigIntegers() {
		// Random pairs agree with their integers
		for (var round = 0; round < 500; round++) {
			var left = KademliaID.Random();
			var right = KademliaID.Random();
			Assert.That(Math.Sign(left.CompareTo(right)), Is.EqualTo(Math.Sign(left.ToBigInteger().CompareTo(right.ToBigInteger()))));
			Assert.That(left.DistanceTo(right).ToBigInteger(), Is.EqualTo(left.ToBigInteger() ^ right.ToBigInteger()));
			Assert.That(KademliaID.FromBigInteger(left.ToBigInteger()), Is.EqualTo(left));
		}

		// The extremes and an integer beyond 160 bits
		Assert.That(KademliaID.Max.ToBigInteger(), Is.EqualTo((BigInteger.One << 160) - 1));
		Assert.That(default(KademliaID) < KademliaID.Max, Is.True);
		Assert.That(() => KademliaID.FromBigInteger(BigInteger.One << 160), Throws.ArgumentException);
	}

	/// <summary>The shared prefix ends at the first differing bit.</summary>
	[Test]
	public void SharedPrefixLengthEndsAtTheFirstDifferingBit() {
		// A single set bit differs from zero at its own index
		for (var bit = 0; bit < KademliaID.BitLength; bit++)
			Assert.That(default(KademliaID).SharedPrefixLength(default(KademliaID).WithBitSet(bit)), Is.EqualTo(bit));
		Assert.That(KademliaID.Max.SharedPrefixLength(KademliaID.Max), Is.EqualTo(KademliaID.BitLength));
	}

	/// <summary>A random identifier with a prefix keeps that prefix, at the boundaries of the identifier's parts too.</summary>
	[Test]
	public void RandomWithPrefixKeepsThePrefix([Values(0, 1, 5, 63, 64, 65, 127, 128, 129, 159, 160)] int prefixLength) {
		// Every draw shares at least the prefix with its source
		var source = KademliaID.Random();
		for (var draw = 0; draw < 100; draw++)
			Assert.That(source.RandomWithPrefix(prefixLength).SharedPrefixLength(source), Is.GreaterThanOrEqualTo(prefixLength));
	}

	/// <summary>A key's identifier is its SHA-1 digest.</summary>
	[Test]
	public void KeyIdentifierIsTheSha1Digest() {
		// The digest of "abc" is the published test vector
		Assert.That(KademliaID.FromKey("abc").ToString(), Is.EqualTo("a9993e364706816aba3e25717850c26c9cd0d89d").IgnoreCase);
	}
}
