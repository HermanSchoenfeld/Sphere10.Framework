// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.NUnit;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Covers <see cref="EncryptedStream{TStream}"/> in <see cref="StreamEncryptionMode.XTS"/> mode: the IEEE 1619 vectors, rewriting in
/// place, ciphertext stealing at the end of the stream, resizing and the data unit tweaks.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class EncryptedStreamXtsTests {
	private static readonly byte[] _key = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f".ToHexByteArray();
	private static readonly byte[] _initializationVector = "a0a1a2a3a4a5a6a7a8a9aaabacadaeaf".ToHexByteArray();

	/// <summary>IEEE 1619-2007 annex B vectors 1 to 3: one 32-byte data unit, its sequence number given as the initialization vector.</summary>
	[TestCase("00000000000000000000000000000000", "00000000000000000000000000000000", 0x0L,
		"0000000000000000000000000000000000000000000000000000000000000000", "917cf69ebd68b2ec9b9fe9a3eadda692cd43d2f59598ed858c02c2652fbf922e")]
	[TestCase("11111111111111111111111111111111", "22222222222222222222222222222222", 0x3333333333L,
		"4444444444444444444444444444444444444444444444444444444444444444", "c454185e6a16936e39334038acef838bfb186fff7480adc4289382ecd6d394f0")]
	[TestCase("fffefdfcfbfaf9f8f7f6f5f4f3f2f1f0", "22222222222222222222222222222222", 0x3333333333L,
		"4444444444444444444444444444444444444444444444444444444444444444", "af85336b597afc1a900b2eb21ec949d292df4c047e0b21532186a5971a227a89")]
	public void MatchesIeee1619Vectors(string dataKeyHex, string tweakKeyHex, long dataUnit, string plaintextHex, string ciphertextHex)
		=> AssertVector(dataKeyHex + tweakKeyHex, dataUnit, plaintextHex.ToHexByteArray(), ciphertextHex.ToHexByteArray());

	/// <summary>
	/// IEEE 1619-2007 annex B vectors 15 to 18: data units of 17 to 20 bytes, which end in a partial block and take ciphertext stealing.
	/// The standard writes their sequence number as the bytes 9a78563412, which are the little-endian number 0x123456789a.
	/// </summary>
	[TestCase(17, "6c1625db4671522d3d7599601de7ca09ed")]
	[TestCase(18, "d069444b7a7e0cab09e24447d24deb1fedbf")]
	[TestCase(19, "e5df1351c0544ba1350b3363cd8ef4beedbf9d")]
	[TestCase(20, "9d84c813f719aa2c7be3f66171c7c5c2edbf9dac")]
	public void MatchesIeee1619CiphertextStealingVectors(int length, string ciphertextHex)
		=> AssertVector("fffefdfcfbfaf9f8f7f6f5f4f3f2f1f0bfbebdbcbbbab9b8b7b6b5b4b3b2b1b0", 0x123456789aL, Enumerable.Range(0, length).Select(index => (byte)index).ToArray(), ciphertextHex.ToHexByteArray());

	/// <summary>Writing a stream in any chunks gives the ciphertext of writing it at once, so rewriting the tail as the stream grows leaves no trace.</summary>
	[Test]
	public void WriteChunkingDoesNotChangeCiphertext([Values(1, 7, 16, 33, 5000)] int chunkSize, [Values(15, 17, 4096, 4097, 4111, 8200)] int length) {
		// One stream is written at once and the other in chunks
		var plaintext = new Random(length).NextBytes(length);
		using var whole = new MemoryStream();
		using (var stream = CreateStream(whole, leaveOpen: true))
			stream.Write(plaintext);
		using var chunked = new MemoryStream();
		using (var stream = CreateStream(chunked, leaveOpen: true))
			for (var offset = 0; offset < length; offset += chunkSize)
				stream.Write(plaintext, offset, Math.Min(chunkSize, length - offset));

		// Both hold the same ciphertext
		Assert.That(chunked.ToArray(), Is.EqualTo(whole.ToArray()));
	}

	/// <summary>Every length reads back what was written, with the stream as long as the plaintext.</summary>
	[Test]
	public void EveryLengthRoundTrips([Values(0, 1, 10, 15, 16, 17, 31, 32, 33, 4095, 4096, 4097, 4111, 4112, 4113, 8191, 100003)] int length) {
		// The plaintext is written and the caller's buffer is left unchanged
		var plaintext = new Random(length).NextBytes(length);
		var original = (byte[])plaintext.Clone();
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, leaveOpen: true);
		stream.Write(plaintext);
		Assert.That(storage.Length, Is.EqualTo(length));
		Assert.That(plaintext, Is.EqualTo(original), "Encryption must not mutate caller buffers.");

		// It reads back from the start, and the ciphertext differs from it
		stream.Position = 0;
		var result = new byte[length];
		stream.ReadExactly(result);
		Assert.That(result, Is.EqualTo(plaintext));
		Assert.That(stream.ReadByte(), Is.EqualTo(-1));
		if (length >= 16)
			Assert.That(storage.ToArray(), Is.Not.EqualTo(plaintext));
	}

	/// <summary>Rewriting bytes in place changes only the ciphertext of the blocks that hold them.</summary>
	[TestCase(5000, 3)]
	[TestCase(4090, 12)]
	[TestCase(0, 1)]
	[TestCase(8000, 40)]
	public void RewritingChangesOnlyTheRewrittenBlocks(int offset, int count) {
		// Three data units are written and their ciphertext kept
		var plaintext = new Random(1).NextBytes(3 * 4096);
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, leaveOpen: true);
		stream.Write(plaintext);
		var before = storage.ToArray();

		// Some bytes are rewritten
		stream.Position = offset;
		stream.Write(Enumerable.Repeat((byte)0x5a, count).ToArray());
		var after = storage.ToArray();

		// Only the blocks holding them changed, and each of those changed completely
		var firstBlock = offset / 16;
		var lastBlock = (offset + count - 1) / 16;
		for (var block = 0; block < after.Length / 16; block++) {
			var changed = !before.AsSpan(block * 16, 16).SequenceEqual(after.AsSpan(block * 16, 16));
			Assert.That(changed, Is.EqualTo(block >= firstBlock && block <= lastBlock), $"Block {block}");
		}
	}

	/// <summary>Equal plaintext encrypts differently at every position and under every initialization vector.</summary>
	[Test]
	public void EqualPlaintextEncryptsDifferentlyByPositionAndVector() {
		// Two data units of zeroes under one vector, and the same under another
		var zeroes = new byte[2 * 4096];
		using var first = new MemoryStream();
		using (var stream = CreateStream(first, leaveOpen: true))
			stream.Write(zeroes);
		using var second = new MemoryStream();
		using (var stream = new EncryptedStream(second, _key, new byte[16], leaveOpen: true))
			stream.Write(zeroes);

		// No two blocks of the first stream match, and the second stream matches the first nowhere
		var blocks = first.ToArray().Chunk(16).Select(block => block.ToHexString()).ToArray();
		Assert.That(blocks.Distinct().Count(), Is.EqualTo(blocks.Length));
		Assert.That(second.ToArray().Chunk(16).Select(block => block.ToHexString()).Intersect(blocks), Is.Empty);
	}

	/// <summary>Data unit u is tweaked by the initialization vector plus u, so a later unit matches a stream that starts at that vector.</summary>
	[Test]
	public void LaterDataUnitsUseTheIncrementedVector() {
		// Two data units under a vector of 0xff..ff and the second unit alone under the vector that follows it, which wraps to zero
		var plaintext = new Random(2).NextBytes(2 * 4096);
		using var both = new MemoryStream();
		using (var stream = new EncryptedStream(both, _key, Enumerable.Repeat((byte)0xff, 16).ToArray(), leaveOpen: true))
			stream.Write(plaintext);
		using var second = new MemoryStream();
		using (var stream = new EncryptedStream(second, _key, new byte[16], leaveOpen: true))
			stream.Write(plaintext.AsSpan(4096));

		// The second unit's ciphertext is the same in both
		Assert.That(both.ToArray()[4096..], Is.EqualTo(second.ToArray()));
	}

	/// <summary>Random seeks, writes, reads and resizes behave as on a plain memory stream.</summary>
	[Test]
	public void BehavesAsAMemoryStream([Values(31, 200, 9000)] int maxSize) {
		// The integration suite compares every operation with a memory stream
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, leaveOpen: true);
		AssertEx.StreamIntegrationTests(maxSize, stream, iterations: 250);
	}

	/// <summary>Resizing keeps the bytes that remain, and growing adds zeroes, across every combination of tails.</summary>
	[Test]
	public void ResizingKeepsTheRemainingBytes([Values(0, 5, 16, 20, 40, 4100, 4113)] int length, [Values(0, 3, 16, 17, 33, 4096, 4120)] int newLength) {
		// The stream is written and resized
		var plaintext = new Random(length).NextBytes(length);
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, leaveOpen: true);
		stream.Write(plaintext);
		stream.SetLength(newLength);

		// It reads back as the plaintext cut or padded with zeroes
		var expected = new byte[newLength];
		plaintext.AsSpan(0, Math.Min(length, newLength)).CopyTo(expected);
		stream.Position = 0;
		var result = new byte[newLength];
		stream.ReadExactly(result);
		Assert.That(result, Is.EqualTo(expected));
		Assert.That(storage.Length, Is.EqualTo(newLength));
	}

	/// <summary>The asynchronous members encrypt and decrypt as the synchronous ones do.</summary>
	[Test]
	public async Task AsynchronousMembersMatchSynchronousOnes() {
		// One stream is written synchronously and the other asynchronously in uneven chunks
		var plaintext = new Random(3).NextBytes(10_000);
		using var synchronous = new MemoryStream();
		using (var stream = CreateStream(synchronous, leaveOpen: true))
			stream.Write(plaintext);
		using var asynchronous = new MemoryStream();
		await using var encrypted = CreateStream(asynchronous, leaveOpen: true);
		for (var offset = 0; offset < plaintext.Length; offset += 777)
			await encrypted.WriteAsync(plaintext.AsMemory(offset, Math.Min(777, plaintext.Length - offset)));

		// Both hold the same ciphertext, which reads back asynchronously
		Assert.That(asynchronous.ToArray(), Is.EqualTo(synchronous.ToArray()));
		encrypted.Position = 0;
		var result = new byte[plaintext.Length];
		await encrypted.ReadExactlyAsync(result);
		Assert.That(result, Is.EqualTo(plaintext));
	}

	/// <summary>XTS refuses keys of the wrong length and streams it cannot rewrite.</summary>
	[Test]
	public void RejectsInvalidKeysAndStreams() {
		// Keys of AES-CTR lengths are refused
		using var storage = new MemoryStream();
		Assert.That(() => new EncryptedStream(storage, new byte[16], _initializationVector), Throws.ArgumentException);
		Assert.That(() => new EncryptedStream(storage, new byte[48], _initializationVector), Throws.ArgumentException);

		// A stream that cannot seek or cannot be read is refused
		using var writeOnly = new WriteOnlyStream(new MemoryStream());
		Assert.That(() => new EncryptedStream(writeOnly, _key, _initializationVector), Throws.ArgumentException);

		// AES-256-XTS is accepted
		using var stream = new EncryptedStream(storage, new byte[64], _initializationVector);
		Assert.That(stream.Mode, Is.EqualTo(StreamEncryptionMode.XTS));
	}

	// Encrypts and decrypts one data unit and compares with a published vector
	private static void AssertVector(string keyHex, long dataUnit, byte[] plaintext, byte[] ciphertext) {
		// The data unit's sequence number is a little-endian initialization vector
		var initializationVector = new byte[16];
		BitConverter.GetBytes(dataUnit).CopyTo(initializationVector, 0);
		using var storage = new MemoryStream();
		using var stream = new EncryptedStream(storage, keyHex.ToHexByteArray(), initializationVector, leaveOpen: true);
		stream.Write(plaintext);
		Assert.That(storage.ToArray(), Is.EqualTo(ciphertext));

		// It decrypts back
		stream.Position = 0;
		var result = new byte[plaintext.Length];
		stream.ReadExactly(result);
		Assert.That(result, Is.EqualTo(plaintext));
	}

	// An XTS stream under the fixture's key and vector
	private static EncryptedStream CreateStream(Stream stream, bool leaveOpen = false) => new(stream, _key, _initializationVector, leaveOpen: leaveOpen);
}
