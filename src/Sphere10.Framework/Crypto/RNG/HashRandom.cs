// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework;

/// <summary>
/// A deterministic cryptographically secure random number generator that generates a sequence of random bytes based on a given seed.
/// The generator works by hashing the seed and then iteratively hashing the resulting bytes, combined with an index, to produce new random bytes.
/// This process ensures that the same seed always produces the same sequence of bytes.
/// The generator uses a counter to add entropy between hash invocations to ensure the output is not predictable within the same seed cycle.
/// </summary>
/// <remarks>
/// This class is designed to be thread-safe and ensures deterministic behavior across multiple threads.
/// </remarks>
public sealed class HashRandom : IRandomNumberGenerator {
	public const int MinimumSeedLength = 16;
	private readonly CHF _chf;
	private readonly SynchronizedObject _lock;
	private readonly byte[] _data;
	private int _index;
	private long _counter;


	public HashRandom()
		: this(SeedGenerator.Generate(chf: CHF.SHA2_256)) {
	}

	public HashRandom(byte[] seed)
		: this(CHF.SHA2_256, seed) {
	}

	public HashRandom(CHF chf, byte[] seed) {
		Guard.ArgumentGT(Hashers.GetDigestSizeBytes(chf), 0, nameof(chf), "Hash function must generate digests larger than 0");
		Guard.ArgumentNotNull(seed, nameof(seed));
		Guard.ArgumentGTE(seed.Length, MinimumSeedLength, nameof(seed), $"Must contain at least {MinimumSeedLength} bytes");
		_chf = chf;
		_index = 0;
		_counter = 0;
		_lock = new SynchronizedObject();
		_data = Hashers.Hash(_chf, Tools.Array.Concat<byte>(seed, EndianBitConverter.Little.GetBytes(_counter)));
	}

	public void NextBytes(Span<byte> result) {
		if (result.Length == 0)
			return;

		// One generation at a time keeps the sequence deterministic when several threads draw from it
		using (_lock.EnterWriteScope()) {
			var count = result.Length;
			var resultIndex = 0;
			Span<byte> counterBytes = stackalloc byte[sizeof(ulong)];
			var bitConverter = EndianBitConverter.Little;
			using (Hashers.EnterBorrowHasherScope(_chf, out var hasher)) {
				while (count > 0) {
					var remainingData = _data.Length - _index;
					var amountToCopy = Math.Min(remainingData, count);
					_data.AsSpan(_index, amountToCopy).CopyTo(result.Slice(resultIndex));
					count -= amountToCopy;
					resultIndex += amountToCopy;
					_index += amountToCopy;
					if (_index >= _data.Length) {
						_counter++;
						bitConverter.WriteTo(_counter, counterBytes);
						hasher.Transform(_data);
						hasher.Transform(counterBytes);
						hasher.GetResult(_data);
						hasher.Reset();
						_index = 0;
					}
				}
			}
		}
	}
}
