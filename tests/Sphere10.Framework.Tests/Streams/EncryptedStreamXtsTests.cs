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
using System.Security.Cryptography;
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
	private const string Ieee1619ChainKeyHex = "27182818284590452353602874713526" + "31415926535897932384626433832795";
	// IEEE 1619-2007 annex B vectors 4 to 9: the ciphertexts of the 512-byte data units the standard prints, by sequence number
	private static readonly Dictionary<long, string> _ieee1619ChainCiphertexts = new() {
		[0x00] = "27a7479befa1d476489f308cd4cfa6e2a96e4bbe3208ff25287dd3819616e89cc78cf7f5e543445f8333d8fa7f56000005279fa5d8b5e4ad40e736ddb4d35412"
			+ "328063fd2aab53e5ea1e0a9f332500a5df9487d07a5c92cc512c8866c7e860ce93fdf166a24912b422976146ae20ce846bb7dc9ba94a767aaef20c0d61ad0265"
			+ "5ea92dc4c4e41a8952c651d33174be51a10c421110e6d81588ede82103a252d8a750e8768defffed9122810aaeb99f9172af82b604dc4b8e51bcb08235a6f434"
			+ "1332e4ca60482a4ba1a03b3e65008fc5da76b70bf1690db4eae29c5f1badd03c5ccf2a55d705ddcd86d449511ceb7ec30bf12b1fa35b913f9f747a8afd1b130e"
			+ "94bff94effd01a91735ca1726acd0b197c4e5b03393697e126826fb6bbde8ecc1e08298516e2c9ed03ff3c1b7860f6de76d4cecd94c8119855ef5297ca67e9f3"
			+ "e7ff72b1e99785ca0a7e7720c5b36dc6d72cac9574c8cbbc2f801e23e56fd344b07f22154beba0f08ce8891e643ed995c94d9a69c9f1b5f499027a78572aeebd"
			+ "74d20cc39881c213ee770b1010e4bea718846977ae119f7a023ab58cca0ad752afe656bb3c17256a9f6e9bf19fdd5a38fc82bbe872c5539edb609ef4f79c203e"
			+ "bb140f2e583cb2ad15b4aa5b655016a8449277dbd477ef2c8d6c017db738b18deb4a427d1923ce3ff262735779a418f20a282df920147beabe421ee5319d0568",
		[0x01] = "264d3ca8512194fec312c8c9891f279fefdd608d0c027b60483a3fa811d65ee59d52d9e40ec5672d81532b38b6b089ce951f0f9c35590b8b978d175213f329bb"
			+ "1c2fd30f2f7f30492a61a532a79f51d36f5e31a7c9a12c286082ff7d2394d18f783e1a8e72c722caaaa52d8f065657d2631fd25bfd8e5baad6e527d763517501"
			+ "c68c5edc3cdd55435c532d7125c8614deed9adaa3acade5888b87bef641c4c994c8091b5bcd387f3963fb5bc37aa922fbfe3df4e5b915e6eb514717bdd2a7407"
			+ "9a5073f5c4bfd46adf7d282e7a393a52579d11a028da4d9cd9c77124f9648ee383b1ac763930e7162a8d37f350b2f74b8472cf09902063c6b32e8c2d9290cefb"
			+ "d7346d1c779a0df50edcde4531da07b099c638e83a755944df2aef1aa31752fd323dcb710fb4bfbb9d22b925bc3577e1b8949e729a90bbafeacf7f7879e7b114"
			+ "7e28ba0bae940db795a61b15ecf4df8db07b824bb062802cc98a9545bb2aaeed77cb3fc6db15dcd7d80d7d5bc406c4970a3478ada8899b329198eb61c193fb62"
			+ "75aa8ca340344a75a862aebe92eee1ce032fd950b47d7704a3876923b4ad62844bf4a09c4dbe8b4397184b7471360c9564880aedddb9baa4af2e75394b08cd32"
			+ "ff479c57a07d3eab5d54de5f9738b8d27f27a9f0ab11799d7b7ffefb2704c95c6ad12c39f1e867a4b7b1d7818a4b753dfd2a89ccb45e001a03a867b187f225dd",
		[0x02] = "fa762a3680b76007928ed4a4f49a9456031b704782e65e16cecb54ed7d017b5e18abd67b338e81078f21edb7868d901ebe9c731a7c18b5e6dec1d6a72e078ac9"
			+ "a4262f860beefa14f4e821018272e411a951502b6e79066e84252c3346f3aa62344351a291d4bedc7a07618bdea2af63145cc7a4b8d4070691ae890cd65733e7"
			+ "946e9021a1dffc4c59f159425ee6d50ca9b135fa6162cea18a939838dc000fb386fad086acce5ac07cb2ece7fd580b00cfa5e98589631dc25e8e2a3daf2ffdec"
			+ "26531659912c9d8f7a15e5865ea8fb5816d6207052bd7128cd743c12c8118791a4736811935eb982a532349e31dd401e0b660a568cb1a4711f552f55ded59f1f"
			+ "15bf7196b3ca12a91e488ef59d64f3a02bf45239499ac6176ae321c4a211ec545365971c5d3f4f09d4eb139bfdf2073d33180b21002b65cc9865e76cb24cd92c"
			+ "874c24c18350399a936ab3637079295d76c417776b94efce3a0ef7206b15110519655c956cbd8b2489405ee2b09a6b6eebe0c53790a12a8998378b33a5b71159"
			+ "625f4ba49d2a2fdba59fbf0897bc7aabd8d707dc140a80f0f309f835d3da54ab584e501dfa0ee977fec543f74186a802b9a37adb3e8291eca04d66520d229e60"
			+ "401e7282bef486ae059aa70696e0e305d777140a7a883ecdcb69b9ff938e8a4231864c69ca2c2043bed007ff3e605e014bcf518138dc3a25c5e236171a2d01d6",
		[0xfd] = "d55f684f81f4426e9fde92a5ff02df2ac896af63962888a97910c1379e20b0a3b1db613fb7fe2e07004329ea5c22bfd33e3dbe4cf58cc608c2c26c19a2e2fe22"
			+ "f98732c2b5cb844cc6c0702d91e1d50fc4382a7eba5635cd602432a2306ac4ce82f8d70c8d9bc15f918fe71e74c622d5cf71178bf6e0b9cc9f2b41dd8dbe441c"
			+ "41cd0c73a6dc47a348f6702f9d0e9b1b1431e948e299b9ec2272ab2c5f0c7be86affa5dec87a0bee81d3d50007edaa2bcfccb35605155ff36ed8edd4a40dcd4b"
			+ "243acd11b2b987bdbfaf91a7cac27e9c5aea525ee53de7b2d3332c8644402b823e94a7db26276d2d23aa07180f76b4fd29b9c0823099c9d62c519880aee7e969"
			+ "7617c1497d47bf3e571950311421b6b734d38b0db91eb85331b91ea9f61530f54512a5a52a4bad589eb69781d537f23297bb459bdad2948a29e1550bf4787e0b"
			+ "e95bb173cf5fab17dab7a13a052a63453d97ccec1a321954886b7a1299faaeecae35c6eaaca753b041b5e5f093bf83397fd21dd6b3012066fcc058cc32c3b09d"
			+ "7562dee29509b5839392c9ff05f51f3166aaac4ac5f238038a3045e6f72e48ef0fe8bc675e82c318a268e43970271bf119b81bf6a982746554f84e72b9f00280"
			+ "a320a08142923c23c883423ff949827f29bbacdc1ccdb04938ce6098c95ba6b32528f4ef78eed778b2e122ddfd1cbdd11d1c0a6783e011fc536d63d053260637",
		[0xfe] = "72efc1ebfe1ee25975a6eb3aa8589dda2b261f1c85bdab442a9e5b2dd1d7c3957a16fc08e526d4b1223f1b1232a11af274c3d70dac57f83e0983c498f1a6f1ae"
			+ "cb021c3e70085a1e527f1ce41ee5911a82020161529cd82773762daf5459de94a0a82adae7e1703c808543c29ed6fb32d9e004327c1355180c995a07741493a0"
			+ "9c21ba01a387882da4f62534b87bb15d60d197201c0fd3bf30c1500a3ecfecdd66d8721f90bcc4c17ee925c61b0a03727a9c0d5f5ca462fbfa0af1c2513a9d9d"
			+ "4b5345bd27a5f6e653f751693e6b6a2b8ead57d511e00e58c45b7b8d005af79288f5c7c22fd4f1bf7a898b03a5634c6a1ae3f9fae5de4f296a2896b23e7ed43e"
			+ "d14fa5a2803f4d28f0d3ffcf24757677aebdb47bb388378708948a8d4126ed1839e0da29a537a8c198b3c66ab00712dd261674bf45a73d67f76914f830ca014b"
			+ "65596f27e4cf62de66125a5566df9975155628b400fbfb3a29040ed50faffdbb18aece7c5c44693260aab386c0a37b11b114f1c415aebb653be468179428d43a"
			+ "4d8bc3ec38813eca30a13cf1bb18d524f1992d44d8b1a42ea30b22e6c95b199d8d182f8840b09d059585c31ad691fa0619ff038aca2c39a943421157361717c4"
			+ "9d322028a74648113bd8c9d7ec77cf3c89c1ec8718ceff8516d96b34c3c614f10699c9abc4ed0411506223bea16af35c883accdbe1104eef0cfdb54e12fb230a",
		[0xff] = "3260ae8dad1f4a32c5cafe3ab0eb95549d461a67ceb9e5aa2d3afb62dece0553193ba50c75be251e08d1d08f1088576c7efdfaaf3f459559571e12511753b07a"
			+ "f073f35da06af0ce0bbf6b8f5ccc5cea500ec1b211bd51f63b606bf6528796ca12173ba39b8935ee44ccce646f90a45bf9ccc567f0ace13dc2d53ebeedc81f58"
			+ "b2e41179dddf0d5a5c42f5d8506c1a5d2f8f59f3ea873cbcd0eec19acbf325423bd3dcb8c2b1bf1d1eaed0eba7f0698e4314fbeb2f1566d1b9253008cbccf45a"
			+ "2b0d9c5c9c21474f4076e02be26050b99dee4fd68a4cf890e496e4fcae7b70f94ea5a9062da0daeba1993d2ccd1dd3c244b8428801495a58b216547e7e847c46"
			+ "d1d756377b6242d2e5fb83bf752b54e0df71e889f3a2bb0f4c10805bf3c590376e3c24e22ff57f7fa965577375325cea5d920db94b9c336b455f6e894c01866f"
			+ "e9fbb8c8d3f70a2957285f6dfb5dcd8cbf54782f8fe7766d4723819913ac773421e3a31095866bad22c86a6036b2518b2059b4229d18c8c2ccbdf906c6cc6e82"
			+ "464ee57bddb0bebcb1dc645325bfb3e665ef7251082c88ebb1cf203bd779fdd38675713c8daadd17e1cabee432b09787b6ddf3304e38b731b45df5df51b78fcf"
			+ "b3d32466028d0ba36555e7e11ab0ee0666061d1645d962444bc47a38188930a84b4d561395c73c087021927ca638b7afc8a8679ccb84c26555440ec7f10445cd"
	};

	/// <summary>
	/// IEEE 1619-2007 annex B vectors 2 and 3: one 32-byte data unit, its sequence number given as the initialization vector. Vector 1 has
	/// equal key halves, which the stream refuses (see <see cref="RefusesAKeyWhoseHalvesAreEqual"/>).
	/// </summary>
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

	/// <summary>
	/// IEEE 1619-2007 annex B vectors 4 to 9: 512-byte data units 00 to ff under one key, each unit's plaintext the ciphertext of the unit
	/// before, of which the standard prints units 00, 01, 02, fd, fe and ff. They check the tweaks of every block of a unit from block 2
	/// on, and the units the standard leaves out decide the plaintext of unit fd.
	/// </summary>
	[Test]
	public void MatchesIeee1619DataUnitChainVectors() {
		// Each unit is a stream of its own whose vector is the unit's sequence number, starting from the bytes 00 to ff twice
		var key = Ieee1619ChainKeyHex.ToHexByteArray();
		var plaintext = Enumerable.Range(0, 512).Select(index => (byte)index).ToArray();
		for (var unit = 0L; unit <= 0xff; unit++) {
			// The printed units are compared in both directions, and every unit's ciphertext is the next unit's plaintext
			if (_ieee1619ChainCiphertexts.TryGetValue(unit, out var ciphertextHex)) {
				var ciphertext = ciphertextHex.ToHexByteArray();
				AssertVector(Ieee1619ChainKeyHex, unit, plaintext, ciphertext);
				plaintext = ciphertext;
				continue;
			}
			using var storage = new MemoryStream();
			using (var stream = new EncryptedStream(storage, key, BitConverter.GetBytes(unit).Concat(new byte[8]).ToArray(), leaveOpen: true))
				stream.Write(plaintext);
			plaintext = storage.ToArray();
		}
	}

	/// <summary>
	/// A stream's data unit u is the IEEE 1619 data unit whose sequence number is the stream's vector plus u, so the plaintexts of vectors 4 to 6
	/// placed 4,096 bytes apart in one stream that starts at unit 00 give their ciphertexts, and so do those of vectors 8 and 9 from unit fe.
	/// The second of the stream's two writes starts inside the first unit, so it carries the tweaks across each later unit's start.
	/// </summary>
	[TestCase(0x00L, 3)]
	[TestCase(0xfeL, 2)]
	public void LaterDataUnitsMatchTheIeee1619Vectors(long firstUnit, int units) {
		// Unit 00 starts with the bytes 00 to ff twice, each later unit with the ciphertext of the unit before, and the rest of each unit is zeroes
		var plaintext = new byte[units * XtsCipher.DataUnitSize];
		for (var index = 0; index < units; index++) {
			var unit = firstUnit + index;
			var unitPlaintext = unit == 0 ? Enumerable.Range(0, 512).Select(value => (byte)value).ToArray() : _ieee1619ChainCiphertexts[unit - 1].ToHexByteArray();
			unitPlaintext.CopyTo(plaintext, index * XtsCipher.DataUnitSize);
		}

		// One stream, whose vector is the first unit's sequence number, is written a block and then the rest at once
		using var storage = new MemoryStream();
		var initializationVector = BitConverter.GetBytes(firstUnit).Concat(new byte[8]).ToArray();
		using (var stream = new EncryptedStream(storage, Ieee1619ChainKeyHex.ToHexByteArray(), initializationVector, leaveOpen: true)) {
			stream.Write(plaintext, 0, XtsCipher.BlockSize);
			stream.Write(plaintext, XtsCipher.BlockSize, plaintext.Length - XtsCipher.BlockSize);
		}

		// The first 512 bytes of each data unit are the standard's ciphertext of that unit
		var stored = storage.ToArray();
		for (var index = 0; index < units; index++) {
			var expected = _ieee1619ChainCiphertexts[firstUnit + index].ToHexByteArray();
			Assert.That(stored.AsSpan(index * XtsCipher.DataUnitSize, 512).ToArray(), Is.EqualTo(expected), $"Data unit {firstUnit + index:x2}");
		}
	}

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

	/// <summary>Random seeks, writes, reads and resizes behave as on a plain memory stream, also while the stream stays shorter than a block.</summary>
	[Test]
	public void BehavesAsAMemoryStream([Values(2, 8, 15, 16, 31, 200, 9000)] int maxSize) {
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
		using var stream = new EncryptedStream(storage, Enumerable.Range(0, 64).Select(index => (byte)index).ToArray(), _initializationVector);
		Assert.That(stream.Mode, Is.EqualTo(StreamEncryptionMode.XTS));
	}

	/// <summary>
	/// A key whose data and tweak halves are equal is refused, as IEEE 1619-2018 and NIST SP 800-38E require, because a tweak encrypted under
	/// the data key reveals the tweaks. IEEE 1619-2007 vector 1, whose halves are both zero, is therefore refused too.
	/// </summary>
	[Test]
	public void RefusesAKeyWhoseHalvesAreEqual([Values(32, 64)] int keyLength) {
		// Zero halves and equal random halves are refused
		using var storage = new MemoryStream();
		var half = new Random(keyLength).NextBytes(keyLength / 2);
		Assert.That(() => new EncryptedStream(storage, new byte[keyLength], _initializationVector), Throws.ArgumentException.With.Property("ParamName").EqualTo("key"));
		Assert.That(() => new EncryptedStream(storage, [.. half, .. half], _initializationVector), Throws.ArgumentException.With.Property("ParamName").EqualTo("key"));

		// Halves that differ in one bit are accepted
		byte[] key = [.. half, .. half];
		key[^1] ^= 1;
		using var stream = new EncryptedStream(storage, key, _initializationVector);
		Assert.That(stream.Mode, Is.EqualTo(StreamEncryptionMode.XTS));
	}

	/// <summary>
	/// A stream shorter than a block has no block to steal from, so each byte is combined with the keystream of its position, which is
	/// block zero's tweak encrypted again under the tweak key (owner's decision of 22 December 2026). Nothing is padded.
	/// </summary>
	[Test]
	public void ShortStreamsCombineWithTheKeystreamOfTheirPosition([Range(0, 15)] int length) {
		// The keystream is computed independently, with AES under the second half of the key
		using var tweakCipher = Aes.Create();
		tweakCipher.Key = _key[16..];
		var tweak = tweakCipher.EncryptEcb(_initializationVector, PaddingMode.None);
		var keyStream = tweakCipher.EncryptEcb(tweak, PaddingMode.None);

		// The stream holds the plaintext combined with it, as long as the plaintext, and reads the plaintext back
		var plaintext = new Random(length).NextBytes(length);
		var expected = (byte[])plaintext.Clone();
		expected.AsSpan().XorWith(keyStream);
		Assert.That(Encrypt(plaintext), Is.EqualTo(expected));
		using var stream = CreateStream(new MemoryStream(expected));
		Assert.That(stream.ReadBytes(length), Is.EqualTo(plaintext));
	}

	/// <summary>
	/// The keystream of a short stream reveals nothing about the tweaks of whole blocks. Were it the data key's encryption of block zero's
	/// tweak, which a block of zeroes also computes, fifteen zeroes and a block of zeroes would give that tweak away, and with it the
	/// ciphertext of chosen plaintext in the later blocks of the data unit.
	/// </summary>
	[Test]
	public void ShortStreamKeystreamRevealsNoTweak() {
		// Fifteen zeroes give the short stream's keystream, and a block of zeroes the data key's encryption of the tweak combined with the tweak
		var keyStream = Encrypt(new byte[15]);
		var zeroBlock = Encrypt(new byte[16]);

		// Every value of the tweak's last byte is guessed
		var predictedGuesses = new List<int>();
		for (var guess = 0; guess < 256; guess++) {
			// The guess completes a candidate tweak of block zero, and block one's tweak is that times x
			var tweak = new byte[16];
			keyStream.CopyTo(tweak, 0);
			tweak.AsSpan(0, 15).XorWith(zeroBlock);
			tweak[15] = (byte)guess;
			var nextTweak = new byte[16];
			for (var index = 0; index < 16; index++)
				nextTweak[index] = (byte)((tweak[index] << 1) | (index > 0 ? tweak[index - 1] >> 7 : 0));
			if (tweak[15] >> 7 != 0)
				nextTweak[0] ^= 0x87;

			// Block one is given the plaintext that makes the data key encrypt what it encrypts for the keystream, were the guess right
			var plaintext = new byte[32];
			nextTweak.CopyTo(plaintext, 16);
			plaintext.AsSpan(16).XorWith(tweak);
			var prediction = (byte[])keyStream.Clone();
			prediction.AsSpan().XorWith(nextTweak);
			if (Encrypt(plaintext).AsSpan(16, 15).SequenceEqual(prediction))
				predictedGuesses.Add(guess);
		}

		// No guess predicts block one's ciphertext
		Assert.That(predictedGuesses, Is.Empty);
	}

	/// <summary>A short stream that grows past a block and shrinks back reads correctly throughout and ends with its first ciphertext again.</summary>
	[Test]
	public void GrowingPastABlockAndShrinkingBackRestoresTheStream([Values(1, 9, 15)] int length, [Values(16, 17, 31, 40)] int grownLength, [Values] bool byWriting) {
		// The short stream is written and its ciphertext kept
		var plaintext = new Random(length * 100 + grownLength).NextBytes(grownLength);
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, leaveOpen: true);
		stream.Write(plaintext.AsSpan(0, length));
		var shortCiphertext = storage.ToArray();

		// It grows past the block by appending the rest of the plaintext, or by resizing, which adds zeroes
		var grown = byWriting ? plaintext : plaintext[..length].Concat(new byte[grownLength - length]).ToArray();
		if (byWriting)
			stream.Write(plaintext.AsSpan(length));
		else
			stream.SetLength(grownLength);
		Assert.That(stream.ReadBytes(0, grownLength), Is.EqualTo(grown));
		Assert.That(storage.ToArray(), Is.EqualTo(Encrypt(grown)), "The grown stream holds the ciphertext of writing it at once.");

		// It shrinks back, holds its first ciphertext again and reads back its first plaintext
		stream.SetLength(length);
		Assert.That(storage.ToArray(), Is.EqualTo(shortCiphertext));
		Assert.That(stream.ReadBytes(0, length), Is.EqualTo(plaintext[..length]));
	}

	/// <summary>
	/// Truncating writes the re-encrypted tail before the backing stream shrinks, so a backing stream that fails to shrink already holds the
	/// shorter stream's ciphertext in its first bytes: cut to the intended length, it reads as the truncated stream.
	/// </summary>
	[TestCase(100, 0)]
	[TestCase(100, 5)]
	[TestCase(100, 40)]
	[TestCase(100, 41)]
	[TestCase(100, 48)]
	[TestCase(100, 85)]
	[TestCase(100, 96)]
	[TestCase(100, 99)]
	[TestCase(4113, 4097)]
	public void ATruncationInterruptedBeforeTheBackingStreamShrinksKeepsItsBytes(int length, int newLength) {
		// The stream is written, and its backing stream fails when asked to shrink, as one would that crashed between the two steps
		var plaintext = new Random(length + newLength).NextBytes(length);
		using var storage = new UnshrinkableMemoryStream();
		using (var stream = CreateStream(storage, leaveOpen: true)) {
			stream.Write(plaintext);
			Assert.That(() => stream.SetLength(newLength), Throws.TypeOf<IOException>());
		}

		// Cut to the intended length, the backing bytes read as the plaintext's first bytes
		using var recovered = CreateStream(new MemoryStream(storage.ToArray()[..newLength]));
		var result = new byte[newLength];
		recovered.ReadExactly(result);
		Assert.That(result, Is.EqualTo(plaintext[..newLength]));
	}

	/// <summary>Rewriting bytes of a short stream in place changes the ciphertext of those bytes and no others, as CTR mode would.</summary>
	[TestCase(1, 0, 1)]
	[TestCase(8, 5, 3)]
	[TestCase(10, 9, 1)]
	[TestCase(15, 0, 15)]
	[TestCase(15, 3, 4)]
	public void RewritingAShortStreamChangesOnlyTheRewrittenBytes(int length, int offset, int count) {
		// The short stream is written and its ciphertext kept
		var plaintext = new Random(length).NextBytes(length);
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, leaveOpen: true);
		stream.Write(plaintext);
		var before = storage.ToArray();

		// Some of its bytes are rewritten with their complements, so every rewritten byte changes
		var replacement = plaintext[offset..(offset + count)].Select(value => (byte)~value).ToArray();
		stream.Position = offset;
		stream.Write(replacement);
		replacement.CopyTo(plaintext, offset);

		// Exactly those bytes changed, the length did not, and the stream reads back the new plaintext
		var after = storage.ToArray();
		Assert.That(after.Length, Is.EqualTo(length));
		Assert.That(Enumerable.Range(0, length).Where(index => before[index] != after[index]), Is.EqualTo(Enumerable.Range(offset, count)));
		Assert.That(stream.ReadBytes(0, length), Is.EqualTo(plaintext));
	}

	/// <summary>The asynchronous members write and read a short stream at random positions, and leave the ciphertext of writing it at once.</summary>
	[Test]
	public async Task ShortStreamsRoundTripAsynchronouslyAtRandomPositions() {
		// A memory stream of plaintext models the encrypted stream
		var random = new Random(15);
		using var model = new MemoryStream();
		using var storage = new MemoryStream();
		await using var stream = CreateStream(storage, leaveOpen: true);
		for (var iteration = 0; iteration < 250; iteration++) {
			// Random bytes are written at a random position up to the end, and the stream stays shorter than a block
			var position = random.Next(0, (int)stream.Length + 1);
			var bytes = random.NextBytes(random.Next(0, 16 - position));
			stream.Position = position;
			model.Position = position;
			await stream.WriteAsync(bytes);
			model.Write(bytes);

			// A random range reads back as the model holds it
			var start = random.Next(0, (int)stream.Length + 1);
			var read = new byte[random.Next(0, (int)stream.Length - start + 1)];
			stream.Position = start;
			await stream.ReadExactlyAsync(read);
			Assert.That(read, Is.EqualTo(model.ToArray().AsSpan(start, read.Length).ToArray()), $"Iteration {iteration}");
		}

		// The ciphertext is that of writing the model's bytes at once
		Assert.That(storage.ToArray(), Is.EqualTo(Encrypt(model.ToArray())));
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

	// The ciphertext of writing plaintext at once to an empty XTS stream under the fixture's key and vector
	private static byte[] Encrypt(byte[] plaintext) {
		// The plaintext goes to a memory stream in one write
		using var storage = new MemoryStream();
		using (var stream = CreateStream(storage, leaveOpen: true))
			stream.Write(plaintext);
		return storage.ToArray();
	}

	// A memory stream that fails to shrink
	private sealed class UnshrinkableMemoryStream : MemoryStream {
		public override void SetLength(long value) {
			// Growing works and shrinking fails
			if (value < Length)
				throw new IOException("The backing stream failed to shrink.");
			base.SetLength(value);
		}
	}
}
