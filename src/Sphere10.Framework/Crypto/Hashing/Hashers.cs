// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Security.Cryptography;


namespace Sphere10.Framework;

/// <summary>
/// Fast, thread-safe static hash methods.
/// </summary>
public static class Hashers {
	// TODO: refactor out the hasher stack and borrowing. It's not really needed and just complicates and slows things.
	private static readonly HasherPool[] Pools;
	private static readonly int[] DigestByteSizes;

	static Hashers() {
		Pools = new HasherPool[byte.MaxValue];
		DigestByteSizes = new int[byte.MaxValue];
		RegisterDefaultAlgorithms();
	}

	// NOTE: attack vector if malicious plug-in library plugs in a man-in-the-middle sniffer to learn private details
	// MUST ACTION!
	public static void Register(CHF algorithm, Func<IHashFunction> constructor) {
		// A hasher borrowed from the replaced pool is disposed when it comes back
		var ix = (int)algorithm;
		DigestByteSizes[ix] = constructor().DigestSize;
		var replaced = Pools[ix];
		Pools[ix] = new HasherPool(constructor);
		replaced?.Retire();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int GetDigestSizeBytes(CHF algorithm)
		=> DigestByteSizes[(int)algorithm];


	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte[] Hash<TItem>(CHF algorithm, TItem item, IItemSerializer<TItem> serializer, Endianness endianness = Sphere10FrameworkDefaults.Endianness) {
		var bytes = serializer.SerializeToBytes(item, endianness);
		return Hash(algorithm, bytes);
	}


	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte[] Hash(CHF algorithm, ReadOnlySpan<byte> bytes) {
		var digestSizeBytes = DigestByteSizes[(int)algorithm];
		var result = new byte[digestSizeBytes > 0 ? digestSizeBytes : bytes.Length];
		Hash(algorithm, bytes, result);
		return result;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte[] HashWithNullSupport(CHF algorithm, byte[] bytes) {
		if (bytes is null)
			return ZeroHash(algorithm);
		return Hash(algorithm, bytes);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void Hash(CHF algorithm, ReadOnlySpan<byte> bytes, Span<byte> result) {
		var pool = GetPool(algorithm);
		var hasher = pool.Borrow();

		try {
			hasher.Compute(bytes, result);
		} finally {
			pool.Return(hasher);
		}
	}

	/// <summary>
	/// Hashes everything that <paramref name="stream"/> holds from its current position. The stream is read in blocks, so a large file never has
	/// to fit in memory, and it is left open at its end.
	/// </summary>
	/// <param name="blockSize">How many bytes are read at a time.</param>
	/// <exception cref="ArgumentException">The algorithm has no fixed digest size.</exception>
	public static byte[] Hash(CHF algorithm, Stream stream, int blockSize = 81920) {
		// A digest of fixed size is what makes the result comparable.
		Guard.ArgumentNotNull(stream, nameof(stream));
		Guard.ArgumentGT(blockSize, 0, nameof(blockSize));
		var digestSizeBytes = DigestByteSizes[(int)algorithm];
		Guard.Argument(digestSizeBytes > 0, nameof(algorithm), "Dynamically sized digest hash functions cannot hash a stream");
		var pool = GetPool(algorithm);
		var hasher = pool.Borrow();

		// Feed the hash function one block at a time.
		var result = new byte[digestSizeBytes];
		var block = new byte[blockSize];
		try {
			int read;
			while ((read = stream.Read(block, 0, block.Length)) > 0)
				hasher.Transform(block.AsSpan(0, read));
			hasher.GetResult(result);
		} finally {
			pool.Return(hasher);
		}
		return result;
	}

	public static byte[] ZeroHash(CHF algorithm) => new byte[DigestByteSizes[(int)algorithm]];  // must be new instance since arrays are mutable and can lead to attack vectors


	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte[] JoinHash(CHF algorithm, ReadOnlySpan<byte> left, ReadOnlySpan<byte> right) {
		var digestSize = DigestByteSizes[(int)algorithm];
		var result = new byte[digestSize > 0 ? digestSize : left.Length + right.Length];
		JoinHash(algorithm, left, right, result);
		return result;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void JoinHash(CHF algorithm, ReadOnlySpan<byte> left, ReadOnlySpan<byte> right, Span<byte> result) {
		var pool = GetPool(algorithm);
		var hasher = pool.Borrow();

		try {
			hasher.Transform(left);
			hasher.Transform(right);
			hasher.GetResult(result);
		} finally {
			pool.Return(hasher);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte[] JoinHash(CHF algorithm, params byte[][] inputs) {
		var digestSize = DigestByteSizes[(int)algorithm];
		var result = new byte[digestSize > 0 ? digestSize : inputs.Sum(l => l.Length)];
		JoinHash(algorithm, result, inputs);
		return result;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void JoinHash(CHF algorithm, Span<byte> result, params byte[][] inputs) {
		var pool = GetPool(algorithm);
		var hasher = pool.Borrow();

		try {
			foreach (var input in inputs)
				hasher.Transform(input);
			hasher.GetResult(result);
		} finally {
			pool.Return(hasher);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte[] Iterate(CHF algorithm, ReadOnlySpan<byte> bytes, int n) {
		var result = new byte[DigestByteSizes[(int)algorithm]];
		Iterate(algorithm, bytes, n, result);
		return result;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void Iterate(CHF algorithm, ReadOnlySpan<byte> bytes, int n, Span<byte> result) {
		var expectedSize = DigestByteSizes[(int)algorithm];
		Guard.Argument(expectedSize > 0, nameof(algorithm), "Dynamically sized digest hash functions cannot be iterated");
		Guard.Argument(result.Length >= expectedSize, nameof(result), $"Expected {expectedSize} bytes");
		if (n == 0) {
			if (bytes.Length != expectedSize)
				throw new ArgumentOutOfRangeException(nameof(bytes), $"Must be {expectedSize} bytes when n = 0");
			bytes.CopyTo(result);
			return;
		}
		var pool = GetPool(algorithm);
		var hasher = pool.Borrow();

		// Keep small chain digests on the stack, with a bounded fallback for registered algorithms.
		Span<byte> previousDigest = expectedSize <= 256 ? stackalloc byte[expectedSize] : new byte[expectedSize];
		scoped ReadOnlySpan<byte> input = bytes;
		try {
			while (n-- > 0) {
				hasher.Compute(input, result);
				result.CopyTo(previousDigest);
				input = previousDigest;
			}
		} finally {
			pool.Return(hasher);
		}
	}


	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void Aggregate(CHF algorithm, IEnumerable<byte[]> digests, Span<byte> result, bool flipJoinHash = false) {
		Guard.Argument(algorithm != CHF.ConcatBytes, nameof(algorithm), "Algorithm not supported");
		Guard.ArgumentNotNullOrEmpty(digests, nameof(digests));
		var expectedSize = DigestByteSizes[(int)algorithm];
		Guard.Argument(result.Length >= expectedSize, nameof(result), $"Expected {expectedSize} bytes");

		var pool = GetPool(algorithm);
		var hasher = pool.Borrow();
		try {
			var aggregatedValue = new byte[expectedSize];
			Tools.Array.Fill<byte>(aggregatedValue, 0);
			//var tail = digests.Head(out var head);
			//head.CopyTo(result);
			foreach (var (item, index) in digests.WithIndex()) {
				if (index == 0) {
					item.CopyTo(result);
					continue;
				}
				if (flipJoinHash) {
					hasher.Transform(item);
					hasher.Transform(result);
				} else {
					hasher.Transform(result);
					hasher.Transform(item);
				}
				hasher.GetResult(result);
			}
		} finally {
			pool.Return(hasher);
		}
	}

	public static byte[] Aggregate(CHF algorithm, IEnumerable<byte[]> digests, bool flipJoinHash = false) {
		var result = new byte[DigestByteSizes[(int)algorithm]];
		Aggregate(algorithm, digests, result, flipJoinHash);
		return result;
	}

	/// <summary>Borrows a reset hasher for <paramref name="algorithm"/> through a scope that returns it to its pool when disposed.</summary>
	/// <param name="hasher">The scope's <see cref="HasherScope.Item"/>. Use it only until the scope is disposed.</param>
	public static HasherScope EnterBorrowHasherScope(CHF algorithm, out IHashFunction hasher) {
		// Hand out the hasher the scope borrowed, which is the one its disposal returns
		var scope = new HasherScope(GetPool(algorithm));
		hasher = scope.Item;
		return scope;
	}

	public static void RegisterDefaultAlgorithms() {
		Register(CHF.ConcatBytes, () => new ConcatBytes());
		if (!Tools.Runtime.IsWasmExecutable()) {
			Register(CHF.SHA2_512, () => new HashAlgorithmAdapter(SHA512.Create()));
			Register(CHF.SHA2_384, () => new HashAlgorithmAdapter(SHA384.Create()));
			Register(CHF.SHA2_256, () => new HashAlgorithmAdapter(SHA256.Create()));
			Register(CHF.SHA1_160, () => new HashAlgorithmAdapter(SHA1.Create()));
		}
		Register(CHF.Blake2b_512, () => new Blake2b(Blake2b._512Config));
		Register(CHF.Blake2b_384, () => new Blake2b(Blake2b._384Config));
		Register(CHF.Blake2b_256, () => new Blake2b(Blake2b._256Config));
		Register(CHF.Blake2b_224, () => new Blake2b(Blake2b._224Config));
		Register(CHF.Blake2b_160, () => new Blake2b(Blake2b._160Config));
		Register(CHF.Blake2b_128, () => new Blake2b(Blake2b._128Config));

	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static HasherPool GetPool(CHF algorithm) {
		var pool = Pools[(int)algorithm];
		Guard.Ensure(pool is not null, $"No implementation for {algorithm} found");
		return pool;
	}

	/// <summary>Borrows a hasher from a pool when created and returns it to the pool when disposed.</summary>
	/// <remarks>Keep one concrete using local. Copies must not independently return the same hasher.</remarks>
	public readonly struct HasherScope : IScope<IHashFunction> {
		private readonly HasherPool _pool;

		/// <summary>Borrows a reset hasher from <paramref name="pool"/>.</summary>
		internal HasherScope(HasherPool pool) {
			// The guard runs before the borrow, so a rejected call takes nothing from the pool
			Guard.ArgumentNotNull(pool, nameof(pool));
			_pool = pool;
			Item = pool.Borrow();
		}

		/// <summary>The borrowed hasher. Use it only until the scope is disposed.</summary>
		public IHashFunction Item { get; }

		/// <summary>Returns <see cref="Item"/> to its pool.</summary>
		public void Dispose() => _pool.Return(Item);

		/// <summary>Disposes at once in the calling thread, as <see cref="Dispose"/> does, and returns a completed task.</summary>
		public ValueTask DisposeAsync() {
			Dispose();
			return ValueTask.CompletedTask;
		}
	}

	// The idle hashers of one algorithm, in one stripe per processor so that threads hashing at the same time seldom meet. A borrow or return
	// takes the write scope of the calling thread's stripe for one stack operation.
	internal sealed class HasherPool {
		private readonly Func<IHashFunction> _constructor;
		private readonly Stripe[] _stripes;

		public HasherPool(Func<IHashFunction> constructor) {
			_constructor = constructor;
			_stripes = new Stripe[Math.Max(1, Environment.ProcessorCount)];
			for (var i = 0; i < _stripes.Length; i++)
				_stripes[i] = new Stripe();
		}

		private Stripe CurrentStripe {
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => _stripes[(uint)Environment.CurrentManagedThreadId % (uint)_stripes.Length];
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public IHashFunction Borrow() {
			// A new hasher is made outside the scope when none is idle. New hashers are reset too, since some (the Blake2Fast adapters)
			// only become usable once initialized
			var stripe = CurrentStripe;
			IHashFunction hasher;
			using (stripe.EnterWriteScope())
				stripe.Idle.TryPop(out hasher);
			hasher ??= _constructor();
			hasher.Reset();
			return hasher;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void Return(IHashFunction hasher) {
			var stripe = CurrentStripe;
			using (stripe.EnterWriteScope()) {
				if (!stripe.Retired) {
					stripe.Idle.Push(hasher);
					return;
				}
			}
			hasher.Dispose();
		}

		public void Retire() {
			// The idle hashers are disposed outside the scopes, and those still borrowed are disposed as they come back
			var idle = new List<IHashFunction>();
			foreach (var stripe in _stripes) {
				using (stripe.EnterWriteScope()) {
					stripe.Retired = true;
					idle.AddRange(stripe.Idle);
					stripe.Idle.Clear();
				}
			}
			foreach (var hasher in idle)
				hasher.Dispose();
		}

		private sealed class Stripe : SynchronizedObject {
			public readonly Stack<IHashFunction> Idle = new();
			public bool Retired;
		}
	}
}
