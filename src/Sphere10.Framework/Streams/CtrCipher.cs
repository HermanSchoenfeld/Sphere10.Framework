// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Security.Cryptography;

namespace Sphere10.Framework;

/// <summary>
/// The AES-CTR transform of an <see cref="EncryptedStream{TStream}"/> in <see cref="StreamEncryptionMode.CTR"/> mode. The byte at a
/// stream position is combined with the keystream block for that position, so encrypting and decrypting are the same operation and
/// any position can be reached directly.
/// </summary>
/// <remarks>Not thread-safe. It caches the keystream block it computed last.</remarks>
internal sealed class CtrCipher : IDisposable {
	private const int BlockSize = 16;
	private readonly Aes _aes;
	private readonly byte[] _initialCounter;
	private readonly byte[] _keyStream;
	private long _cachedBlock = -1;

	/// <summary>Creates the transform.</summary>
	/// <param name="key">The 16-, 24- or 32-byte AES key, copied.</param>
	/// <param name="initialCounter">The 16-byte counter of position zero, copied.</param>
	public CtrCipher(byte[] key, byte[] initialCounter) {
		// ECB encrypts the counter blocks only, and the first one is computed here so a bad key fails at construction
		_initialCounter = (byte[])initialCounter.Clone();
		_keyStream = new byte[BlockSize];
		_aes = Aes.Create();
		try {
			_aes.Key = key;
			_aes.EncryptEcb(_initialCounter, _keyStream, PaddingMode.None);
			CryptographicOperations.ZeroMemory(_keyStream);
		} catch {
			CryptographicOperations.ZeroMemory(_keyStream);
			_aes.Dispose();
			throw;
		}
	}

	/// <summary>Encrypts or decrypts bytes in place.</summary>
	/// <param name="buffer">The bytes.</param>
	/// <param name="position">The stream position of the first byte.</param>
	public void Transform(Span<byte> buffer, long position) {
		// Each block's keystream is the encrypted counter of that block
		ValidateRange(position, buffer.Length);
		Span<byte> counter = stackalloc byte[BlockSize];
		while (!buffer.IsEmpty) {
			var block = position / BlockSize;
			if (_cachedBlock != block) {
				GetCounter(block, counter);
				_aes.EncryptEcb(counter, _keyStream, PaddingMode.None);
				_cachedBlock = block;
			}
			var offset = (int)(position % BlockSize);
			var count = Math.Min(BlockSize - offset, buffer.Length);
			buffer[..count].XorWith(_keyStream.AsSpan(offset, count));
			position += count;
			buffer = buffer[count..];
		}
	}

	/// <summary>Checks that every byte of a range has a counter, before anything is read or written.</summary>
	/// <param name="position">The stream position of the first byte.</param>
	/// <param name="count">The number of bytes.</param>
	public void ValidateRange(long position, int count) {
		// The last byte decides, because counters only grow
		if (count == 0)
			return;
		var lastPosition = checked(position + (count - 1));
		Guard.Ensure(lastPosition < long.MaxValue, "The resulting stream position would overflow.");
		Span<byte> counter = stackalloc byte[BlockSize];
		GetCounter(lastPosition / BlockSize, counter);
	}

	/// <summary>Clears the cached keystream and releases the cipher.</summary>
	public void Dispose() {
		using var cleanup = Tools.Scope.ExecuteOnDispose(_aes.Dispose);
		CryptographicOperations.ZeroMemory(_keyStream);
	}

	// The initial counter plus the block number, as a big-endian 128-bit number
	private void GetCounter(long block, Span<byte> counter) {
		_initialCounter.CopyTo(counter);
		var carry = (ulong)block;
		for (var index = BlockSize - 1; index >= 0; index--) {
			carry += counter[index];
			counter[index] = (byte)carry;
			carry >>= 8;
		}
		Guard.Ensure(carry == 0, "CTR counter exhausted. A new key/counter is required.");
	}
}
