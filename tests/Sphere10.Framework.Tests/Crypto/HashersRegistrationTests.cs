// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[NonParallelizable]
public class HashersRegistrationTests {
	[Test]
	public void RegisterDisposesIdleHashersAndThoseThatComeBackFromTheReplacedPool() {
		// Blake2b_128 is registered again with its default constructor at the end
		var made = new SynchronizedList<TrackedHasher>();
		Hashers.Register(CHF.Blake2b_128, () => Track(made));
		try {
			var idleScope = Hashers.EnterBorrowHasherScope(CHF.Blake2b_128, out var idle);
			idleScope.Dispose();
			var heldScope = Hashers.EnterBorrowHasherScope(CHF.Blake2b_128, out var held);
			Assert.That(held, Is.SameAs(idle));
			using (Hashers.EnterBorrowHasherScope(CHF.Blake2b_128, out var other))
				Assert.That(other, Is.Not.SameAs(held));

			Hashers.Register(CHF.Blake2b_128, () => Track(made));
			Assert.That(((TrackedHasher)held).Disposed, Is.False, "A borrowed hasher was disposed while still in use.");
			Assert.That(made.Count(hasher => hasher.Disposed), Is.EqualTo(1), "The idle hasher of the replaced pool was not disposed.");
			heldScope.Dispose();
			Assert.That(((TrackedHasher)held).Disposed, Is.True, "A hasher that came back to the replaced pool was kept.");

			using (Hashers.EnterBorrowHasherScope(CHF.Blake2b_128, out var fresh))
				Assert.That(fresh, Is.Not.SameAs(held));
		} finally {
			Hashers.Register(CHF.Blake2b_128, () => new Blake2b(Blake2b._128Config));
		}
	}

	[Test]
	public async Task ConcurrentHashingGivesTheKnownDigestOnEveryThread() {
		var expected = Hashers.Hash(CHF.SHA2_256, "abc"u8);
		var digests = await Task.WhenAll(Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
			Enumerable.Range(0, 2000).Select(_ => Hashers.Hash(CHF.SHA2_256, "abc"u8)).ToArray())));
		Assert.That(digests.SelectMany(digest => digest).All(digest => digest.AsSpan().SequenceEqual(expected)), Is.True);
	}

	private static IHashFunction Track(SynchronizedList<TrackedHasher> made) {
		var hasher = new TrackedHasher(new Blake2b(Blake2b._128Config));
		made.Add(hasher);
		return hasher;
	}

	private sealed class TrackedHasher : IHashFunction {
		private readonly IHashFunction _inner;

		public TrackedHasher(IHashFunction inner) => _inner = inner;

		public bool Disposed { get; private set; }

		public int DigestSize => _inner.DigestSize;

		public void Compute(ReadOnlySpan<byte> input, Span<byte> output) => _inner.Compute(input, output);

		public void Transform(ReadOnlySpan<byte> data) => _inner.Transform(data);

		public void GetResult(Span<byte> result) => _inner.GetResult(result);

		public void Reset() => _inner.Reset();

		public object Clone() => new TrackedHasher((IHashFunction)_inner.Clone());

		public void Dispose() {
			Disposed = true;
			_inner.Dispose();
		}
	}
}
