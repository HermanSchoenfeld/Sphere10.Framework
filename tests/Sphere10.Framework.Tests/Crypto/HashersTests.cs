// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using NUnit.Framework;
using System.Linq;
namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class HashersTests {

	[Test]
	public void Aggregate_Empty() {
		Assert.Throws<ArgumentException>(() => Hashers.Aggregate(CHF.SHA2_256, Enumerable.Empty<byte[]>()));
	}

	[Test]
	public void Aggregate([Values(1, 2, 3, 100)] int n) {
		var rng = new Random(31337 * (n + 1));
		var items = Tools.Collection.Generate(() => rng.NextBytes(32)).Take(n).ToArray();

		var expected = items[0];
		foreach (var item in items.Skip(1))
			expected = Hashers.JoinHash(CHF.SHA2_256, expected, item);

		Assert.That(Hashers.Aggregate(CHF.SHA2_256, items), Is.EqualTo(expected));
	}

	/// <summary>A stream hashes to what its bytes hash to, whatever the block size, and stays open.</summary>
	[Test]
	public void AStreamHashesLikeItsBytes([Values(0, 1, 31, 32, 33, 1000)] int length, [Values(1, 32, 81920)] int blockSize) {
		// Hash the same bytes both ways.
		var bytes = new Random(31337 * (length + 1)).NextBytes(length);
		using var stream = new MemoryStream(bytes);
		var hash = Hashers.Hash(CHF.SHA2_256, stream, blockSize);

		// The stream was read to its end and not closed.
		Assert.That(hash, Is.EqualTo(Hashers.Hash(CHF.SHA2_256, bytes)));
		Assert.That(stream.Position, Is.EqualTo(length));
		Assert.That(stream.CanRead, Is.True);
	}

	/// <summary>A stream is hashed from where it stands, so what was read before is left out.</summary>
	[Test]
	public void AStreamIsHashedFromItsPosition() {
		// Skip the first ten bytes.
		var bytes = new Random(31337).NextBytes(100);
		using var stream = new MemoryStream(bytes) { Position = 10 };

		// Only the rest is hashed.
		Assert.That(Hashers.Hash(CHF.SHA2_256, stream), Is.EqualTo(Hashers.Hash(CHF.SHA2_256, bytes.AsSpan(10))));
	}

	/// <summary>An algorithm without a fixed digest size cannot hash a stream.</summary>
	[Test]
	public void AStreamNeedsADigestOfFixedSize()
		=> Assert.Throws<ArgumentException>(() => Hashers.Hash(CHF.ConcatBytes, new MemoryStream([1, 2, 3])));

}

