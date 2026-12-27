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
/// The AES-XTS transform (IEEE 1619) of an <see cref="EncryptedStream{TStream}"/> in <see cref="StreamEncryptionMode.XTS"/> mode.
/// Every 16-byte block is encrypted under a tweak of its own position, so a block can be rewritten without touching the others.
/// </summary>
/// <remarks>
/// Data units are 4,096 bytes. Data unit u is tweaked by the initialization vector plus u, read as a little-endian 128-bit number,
/// so with a zero vector it is IEEE 1619 data unit sequence number u and the transform reproduces the standard's vectors.
/// A stream whose length is not a whole number of blocks ends in a partial block, which takes the ciphertext stealing of IEEE 1619
/// with the block before it. That block may lie in the previous data unit, a case the standard leaves out because its data units never
/// end that way. The last whole block and the partial one therefore depend on the length, and the stream rewrites both when the length
/// changes. A stream shorter than one block has no block to steal from, so its bytes are combined with a keystream of their position,
/// block zero's tweak encrypted under the tweak key (the owner's decision of 22 December 2026). Nothing is padded, and rewriting one of
/// those bytes in place exposes it, as CTR mode would. The tweak key keeps that keystream apart from every encryption a whole block
/// makes, so it reveals nothing about the tweaks.
/// Data unit u of a stream whose vector is v shares its tweaks with data unit zero of a stream whose vector is v + u, so streams under
/// one key need random vectors, which keep such overlaps improbable. A key whose two halves are equal is refused.
/// Not thread-safe.
/// </remarks>
internal sealed class XtsCipher : IDisposable {
	public const int BlockSize = 16;
	public const int DataUnitSize = 4096;
	private const int BlocksPerDataUnit = DataUnitSize / BlockSize;
	private readonly Aes _dataCipher;
	private readonly Aes _tweakCipher;
	private readonly byte[] _initializationVector;

	/// <summary>Creates the transform.</summary>
	/// <param name="key">
	/// The 32- or 64-byte key, copied. Its first half encrypts the data and its second half the tweaks, and the halves must differ.
	/// </param>
	/// <param name="initializationVector">The 16-byte tweak of data unit zero, copied.</param>
	/// <exception cref="ArgumentException">The key's halves are equal.</exception>
	public XtsCipher(byte[] key, byte[] initializationVector) {
		// The key is split as IEEE 1619 splits it, and the halves are cleared once the ciphers hold them
		_initializationVector = (byte[])initializationVector.Clone();
		var dataKey = key[..(key.Length / 2)];
		var tweakKey = key[(key.Length / 2)..];
		using var clearDataKey = Tools.Scope.ExecuteOnDispose<byte[]>(static bytes => CryptographicOperations.ZeroMemory(bytes), dataKey);
		using var clearTweakKey = Tools.Scope.ExecuteOnDispose<byte[]>(static bytes => CryptographicOperations.ZeroMemory(bytes), tweakKey);

		// Equal halves would encrypt each tweak under the data key, which reveals the tweaks, so IEEE 1619-2018 and NIST SP 800-38E refuse them.
		// The comparison takes the same time wherever the halves differ
		Guard.Argument(!CryptographicOperations.FixedTimeEquals(dataKey, tweakKey), nameof(key), "AES-XTS requires a key whose two halves differ.");
		_dataCipher = Aes.Create();
		_tweakCipher = Aes.Create();
		try {
			_dataCipher.Key = dataKey;
			_tweakCipher.Key = tweakKey;
		} catch {
			_dataCipher.Dispose();
			_tweakCipher.Dispose();
			throw;
		}
	}

	/// <summary>Where the bytes whose encryption depends on the stream's length begin: the last whole block and the partial block after it.</summary>
	/// <param name="length">The stream's length.</param>
	/// <returns>The position of the tail, or <paramref name="length"/> itself when the stream ends on a block boundary and has none.</returns>
	public static long GetTailStart(long length)
		=> length % BlockSize == 0 ? length : Math.Max(0, length - length % BlockSize - BlockSize);

	/// <summary>Widens a range of a stream to the region that must be decrypted to read it.</summary>
	/// <param name="start">The position of the range's first byte.</param>
	/// <param name="end">The position after the range's last byte, at most <paramref name="length"/>.</param>
	/// <param name="length">The stream's length.</param>
	/// <param name="regionStart">The position of the region's first byte.</param>
	/// <param name="regionEnd">The position after the region's last byte.</param>
	public static void GetReadRegion(long start, long end, long length, out long regionStart, out long regionEnd) {
		// Whole blocks are read, and a range that reaches into the tail takes all of it, because its two blocks decrypt together
		regionStart = AlignDown(start);
		regionEnd = Math.Min(AlignUp(end), length);
		var tailStart = GetTailStart(length);
		if (regionEnd > tailStart) {
			regionStart = Math.Min(regionStart, tailStart);
			regionEnd = length;
		}
	}

	/// <summary>Widens a write to the region whose ciphertext it changes, which includes the tails of the old and the new length.</summary>
	/// <param name="start">The position of the first byte written, at most <paramref name="length"/>.</param>
	/// <param name="end">The position after the last byte written.</param>
	/// <param name="length">The stream's length before the write.</param>
	/// <param name="regionStart">The position of the region's first byte.</param>
	/// <param name="regionEnd">The position after the region's last byte, at most the length after the write.</param>
	public static void GetWriteRegion(long start, long end, long length, out long regionStart, out long regionEnd) {
		// Whole blocks are rewritten
		var newLength = Math.Max(length, end);
		regionStart = AlignDown(start);
		regionEnd = Math.Min(AlignUp(end), newLength);

		// The old tail is re-encrypted when the write reaches into it, which every write that grows the stream does
		var oldTailStart = GetTailStart(length);
		if (oldTailStart < length && end > oldTailStart) {
			regionStart = Math.Min(regionStart, oldTailStart);
			regionEnd = Math.Max(regionEnd, length);
		}

		// A region that reaches the new tail takes all of it
		var newTailStart = GetTailStart(newLength);
		if (regionEnd > newTailStart) {
			regionStart = Math.Min(regionStart, newTailStart);
			regionEnd = newLength;
		}
	}

	/// <summary>Encrypts a region of a stream in place.</summary>
	/// <param name="region">The region's bytes. It starts on a block boundary and ends on one before the tail, or at the end of the stream.</param>
	/// <param name="regionStart">The stream position of the region's first byte.</param>
	/// <param name="length">The stream's length, which decides where the tail is.</param>
	public void Encrypt(Span<byte> region, long regionStart, long length) => Transform(region, regionStart, length, true);

	/// <summary>Decrypts a region of a stream in place.</summary>
	/// <param name="region">The region's bytes. It starts on a block boundary and ends on one before the tail, or at the end of the stream.</param>
	/// <param name="regionStart">The stream position of the region's first byte.</param>
	/// <param name="length">The stream's length, which decides where the tail is.</param>
	public void Decrypt(Span<byte> region, long regionStart, long length) => Transform(region, regionStart, length, false);

	/// <summary>Releases both ciphers.</summary>
	public void Dispose() {
		using var cleanup = Tools.Scope.ExecuteOnDispose(_tweakCipher.Dispose);
		_dataCipher.Dispose();
	}

	// Encrypts or decrypts a region, block by block up to the tail and then the tail itself
	private void Transform(Span<byte> region, long regionStart, long length, bool encrypt) {
		// A region starts on a block, and ends on a block before the tail or at the end of the stream
		var regionEnd = regionStart + region.Length;
		var tailStart = GetTailStart(length);
		Guard.Argument(regionStart % BlockSize == 0 && (regionEnd == length ? regionStart <= tailStart : regionEnd % BlockSize == 0 && regionEnd <= tailStart),
			nameof(region), "The region does not start and end where XTS can transform it.");

		// Whole blocks before the tail are independent of each other
		var wholeLength = (int)(Math.Min(regionEnd, tailStart) - regionStart);
		TransformBlocks(region[..wholeLength], regionStart / BlockSize, encrypt);
		if (wholeLength == region.Length)
			return;

		// A stream shorter than a block has none to steal from and is combined with a keystream, block zero's tweak encrypted under the
		// tweak key (owner, 22 December 2026). Under the data key it would equal what a block of zeroes encrypts, so the ciphertexts of
		// fifteen zeroes and of a zero block would together reveal the tweak
		var tail = region[wholeLength..];
		using var scratchScope = Tools.Scope.EnterBorrowArrayScope(2 * BlockSize, clearArray: true);
		var scratch = scratchScope.Item.AsSpan(0, BlockSize);
		var stolen = scratchScope.Item.AsSpan(BlockSize, BlockSize);
		if (length < BlockSize) {
			GetTweak(0, scratch);
			_tweakCipher.EncryptEcb(scratch, stolen, PaddingMode.None);
			tail.XorWith(stolen);
			return;
		}

		// The last whole block and the partial one take ciphertext stealing, which encrypts the last whole block under the partial block's tweak
		var partialLength = tail.Length - BlockSize;
		var lastWholeBlock = tailStart / BlockSize;
		if (encrypt) {
			TransformBlocks(tail[..BlockSize], lastWholeBlock, true);
			tail[..BlockSize].CopyTo(stolen);
			tail[BlockSize..].CopyTo(stolen);
			tail[..partialLength].CopyTo(tail[BlockSize..]);
			TransformBlocks(stolen, lastWholeBlock + 1, true);
		} else {
			TransformBlocks(tail[..BlockSize], lastWholeBlock + 1, false);
			tail[..BlockSize].CopyTo(stolen);
			tail[BlockSize..].CopyTo(stolen);
			tail[..partialLength].CopyTo(tail[BlockSize..]);
			TransformBlocks(stolen, lastWholeBlock, false);
		}
		stolen.CopyTo(tail[..BlockSize]);
	}

	// Combines each block with its tweak, encrypts or decrypts it and combines it with the tweak again, a data unit at a time
	private void TransformBlocks(Span<byte> blocks, long firstBlock, bool encrypt) {
		// The tweaks and the cipher's output are kept in borrowed buffers that are cleared on return
		if (blocks.IsEmpty)
			return;
		var chunkSize = Math.Min(blocks.Length, DataUnitSize);
		using var tweakScope = Tools.Scope.EnterBorrowArrayScope(chunkSize, clearArray: true);
		using var outputScope = Tools.Scope.EnterBorrowArrayScope(chunkSize, clearArray: true);

		// Each chunk goes through the cipher in one call
		while (!blocks.IsEmpty) {
			var count = Math.Min(blocks.Length, DataUnitSize);
			var chunk = blocks[..count];
			var tweaks = tweakScope.Item.AsSpan(0, count);
			var output = outputScope.Item.AsSpan(0, count);
			FillTweaks(tweaks, firstBlock);
			chunk.XorWith(tweaks);
			if (encrypt)
				_dataCipher.EncryptEcb(chunk, output, PaddingMode.None);
			else
				_dataCipher.DecryptEcb(chunk, output, PaddingMode.None);
			output.XorWith(tweaks);
			output.CopyTo(chunk);
			firstBlock += count / BlockSize;
			blocks = blocks[count..];
		}
	}

	// Writes the tweaks of consecutive blocks: a data unit's first is its encrypted number and each later one the one before times x
	private void FillTweaks(Span<byte> tweaks, long firstBlock) {
		// The tweak of the first block is computed directly and the rest follow from it
		Span<byte> tweak = stackalloc byte[BlockSize];
		var block = firstBlock;
		GetTweak(block, tweak);
		tweak.CopyTo(tweaks);
		for (var offset = BlockSize; offset < tweaks.Length; offset += BlockSize) {
			block++;
			if (block % BlocksPerDataUnit == 0)
				GetTweak(block, tweak);
			else
				MultiplyByX(tweak);
			tweak.CopyTo(tweaks[offset..]);
		}
	}

	// The tweak of one block: the initialization vector plus the data unit number, encrypted, then multiplied by x once per block before it in the unit
	private void GetTweak(long block, Span<byte> tweak) {
		// The data unit number is added as a little-endian 128-bit number, wrapping at 2^128
		Span<byte> unit = stackalloc byte[BlockSize];
		_initializationVector.CopyTo(unit);
		var carry = (ulong)(block / BlocksPerDataUnit);
		for (var index = 0; index < BlockSize && carry != 0; index++) {
			carry += unit[index];
			unit[index] = (byte)carry;
			carry >>= 8;
		}

		// The encrypted unit number is the tweak of the unit's first block
		_tweakCipher.EncryptEcb(unit, tweak, PaddingMode.None);
		for (var index = block % BlocksPerDataUnit; index > 0; index--)
			MultiplyByX(tweak);
	}

	// Multiplies a little-endian element of GF(2^128) by x, reducing by x^128 + x^7 + x^2 + x + 1
	private static void MultiplyByX(Span<byte> tweak) {
		// Each byte is shifted left and takes the top bit of the byte below it
		var carry = 0;
		for (var index = 0; index < BlockSize; index++) {
			var next = tweak[index] >> 7;
			tweak[index] = (byte)((tweak[index] << 1) | carry);
			carry = next;
		}
		if (carry != 0)
			tweak[0] ^= 0x87;
	}

	// The block boundary at or before a position
	private static long AlignDown(long position) => position - position % BlockSize;

	// The block boundary at or after a position
	private static long AlignUp(long position) => AlignDown(position + BlockSize - 1);
}
