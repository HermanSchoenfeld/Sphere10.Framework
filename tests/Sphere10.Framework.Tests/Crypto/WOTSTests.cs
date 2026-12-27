// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
namespace Sphere10.Framework.Tests;

[TestFixture]
public class WOTSTests {

	/// <summary>The number of signatures that each repeated signing test makes with one scheme instance.</summary>
	private const int SigningIterations = 32;

	[Test]
	public void Signature_Consistency(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized
	) {
		var wots = new WOTS(w, algorithm, optimized);
		var key = wots.GenerateKeys();
		var sig = wots.Sign(key.PrivateKey, System.Text.Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog"));
		var sig2 = wots.Sign(key.PrivateKey, System.Text.Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog"));
		Assert.That(sig.AsFlatSpan().Slice(..^wots.Config.DigestSize).SequenceEqual(sig2.AsFlatSpan().Slice(..^wots.Config.DigestSize)), Is.True);
	}

	[Test]
	public void Digest_All_0(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized
	) {
		var wots = new WOTS(w, algorithm, optimized);
		var digest = Tools.Array.Gen<byte>(wots.Config.DigestSize, 0);
		var key = wots.GenerateKeys();
		var sig = wots.SignDigest(key.PrivateKey, digest);
		// signature should be 2^w-1'th hash into the hash chain (private key is 1st) (exclusing digest)
		Assert.That(key
				.PrivateKey
				.GetRows()
				.Take(wots.Config.SignatureDigits)
				.Select(x => Hashers.Iterate(wots.Config.HashFunction, x, wots.Config.ChainLength))
				.SelectMany(x => x)
				.ToArray(), Is.EqualTo(sig.ToFlatArray().Take(wots.Config.SignatureDigits * wots.Config.DigestSize)));
	}

	[Test]
	public void Digest_All_1(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTS(w, algorithm, optimized);
		var digest = Tools.Array.Gen<byte>(wots.Config.DigestSize, 255);
		var key = wots.GenerateKeys();
		var sig = wots.SignDigest(key.PrivateKey, digest);
		// signature should be the private key (minus checksum), for the digits that the digest fills
		var filledDigits = wots.Config.DigestSize * 8 / wots.Config.W;
		var nonFracitionalSignatureDigits = Math.Min(wots.Config.SignatureDigits - (wots.Config.SignatureDigits % wots.Config.W), filledDigits);
		Assert.That(key.PrivateKey.ToFlatArray().Take(nonFracitionalSignatureDigits * wots.Config.DigestSize), Is.EqualTo(sig.ToFlatArray().Take(nonFracitionalSignatureDigits * wots.Config.DigestSize)));
	}

	[Test]
	public void SigVerify_All_0(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTS(w, algorithm, optimized);
		var digest = Tools.Array.Gen<byte>(wots.Config.DigestSize, 0);
		var key = wots.GenerateKeys();
		Assert.That(wots.VerifyDigest(wots.SignDigest(key.PrivateKey, digest), key.PublicKey, digest), Is.True);
	}

	[Test]
	public void SigVerify_All_1(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTS(w, algorithm, optimized);
		var digest = Tools.Array.Gen<byte>(wots.Config.DigestSize, 1);
		var key = wots.GenerateKeys();
		Assert.That(wots.VerifyDigest(wots.SignDigest(key.PrivateKey, digest), key.PublicKey, digest), Is.True);
	}

	[Test]
	public void SigVerify_1(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTS(w, algorithm, optimized);
		var key = wots.GenerateKeys();
		var message = System.Text.Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog");
		var sig = wots.Sign(key.PrivateKey, message);
		Assert.That(wots.Verify(sig, key.PublicKey, message), Is.True);
	}

	[Test]
	public void SigVerify_w16() {
		var wots = new WOTS(16);
		var key = wots.GenerateKeys();
		var message = System.Text.Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog");
		var sig = wots.Sign(key.PrivateKey, message);
		Assert.That(wots.Verify(sig, key.PublicKey, message), Is.True);
	}

	[Test]
	public void SigVerify_Fail(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTS(w, algorithm, optimized);
		var key = wots.GenerateKeys();
		var message = System.Text.Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog");
		var sig = wots.Sign(key.PrivateKey, message);
		unchecked {
			sig[0, 0] = (byte)(sig[0, 0] + 1);
			Assert.That(wots.Verify(sig, key.PublicKey, message), Is.False);
		}
	}

	[Test]
	public void SigVerify_Integration_1(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTS(w, algorithm, optimized);
		const int TestRounds = 10;
		var RNG = new Random(3117);
		var key = wots.GenerateKeys(RNG.NextBytes(100));
		for (var i = 0; i < TestRounds; i++) {
			var message = RNG.NextBytes(RNG.Next(0, 100));
			var sig = wots.Sign(key.PrivateKey, message);
			Assert.That(wots.Verify(sig, key.PublicKey, message), Is.True);

			// flip a random byte
			var row = RNG.Next(0, sig.GetLength(0));
			var col = RNG.Next(0, sig.GetLength(1));
			unchecked {
				sig[row, col] += 1;
			}
			Assert.That(wots.Verify(sig, key.PublicKey, message), Is.False);
		}
	}

	#region Repeated Signing

	/// <summary>Checks that every signature verifies when one scheme instance signs messages of growing length, each under a fresh one-time key.</summary>
	[Test]
	public void SignVerify_RepeatedWithOneScheme_EverySignatureVerifies(
		[Values(CHF.SHA2_256, CHF.Blake2b_160, CHF.SHA2_512)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign and verify through one scheme instance, starting with an empty message
		var wots = new WOTS(w, algorithm, optimized);
		var random = new Random(31337);
		for (var iteration = 0; iteration < SigningIterations; iteration++) {
			var keys = wots.GenerateKeys(random.NextBytes(32));
			var message = random.NextBytes(iteration * 16);
			var signature = wots.Sign(keys.PrivateKey, message);
			Assert.That(wots.Verify(signature, keys.PublicKey, message), Is.True, $"Signature {iteration} over a {message.Length}-byte message did not verify");
		}
	}

	/// <summary>Checks that a key always gives a digest the same signature, also after other digests and through another scheme instance.</summary>
	[Test]
	public void SignDigest_RepeatedForOneDigest_GivesTheSameSignature(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest as the reference signature
		var wots = new WOTS(w, algorithm, optimized);
		var random = new Random(31337);
		var seed = random.NextBytes(32);
		var keys = wots.GenerateKeys(seed);
		var digest = random.NextBytes(wots.Config.DigestSize);
		var signature = wots.SignDigest(keys.PrivateKey, digest);

		// Sign it again after each of several other digests
		for (var iteration = 0; iteration < SigningIterations; iteration++) {
			wots.SignDigest(keys.PrivateKey, random.NextBytes(wots.Config.DigestSize));
			Assert.That(wots.SignDigest(keys.PrivateKey, digest), Is.EqualTo(signature), $"The signature changed after {iteration + 1} other digests");
		}

		// Sign it through another scheme instance, with the key generated again from the seed
		var otherInstance = new WOTS(w, algorithm, optimized);
		Assert.That(otherInstance.SignDigest(otherInstance.GenerateKeys(seed).PrivateKey, digest), Is.EqualTo(signature), "Another instance signed differently");
	}

	#endregion

	#region Rejected Digests And Signatures

	/// <summary>Checks that signing refuses a digest of any length other than the scheme's digest length, the empty digest included.</summary>
	[Test]
	public void SignDigest_DigestOfOtherLength_Throws(
		[Values(CHF.SHA2_256, CHF.Blake2b_160, CHF.SHA2_512)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest of the scheme's digest length
		var wots = new WOTS(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var size = wots.Config.DigestSize;
		var digest = random.NextBytes(size * 2);
		Assert.That(() => wots.SignDigest(keys.PrivateKey, digest.AsSpan(0, size)), Throws.Nothing, "A digest of the scheme's length was refused");

		// Sign an empty digest, a digest one byte shorter or longer and a digest of twice the length
		foreach (var length in new[] { 0, size - 1, size + 1, size * 2 })
			Assert.That(() => wots.SignDigest(keys.PrivateKey, digest.AsSpan(0, length)), Throws.ArgumentException, $"A {length}-byte digest was not refused");
	}

	/// <summary>
	/// Checks that verification refuses a digest of any length other than the scheme's digest length, the empty digest included. A digest
	/// with its last zero byte cut off is one of them, although it reads as the same number.
	/// </summary>
	[Test]
	public void VerifyDigest_DigestOfOtherLength_Throws(
		[Values(CHF.SHA2_256, CHF.Blake2b_160, CHF.SHA2_512)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest of the scheme's digest length that ends in a zero byte
		var wots = new WOTS(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var size = wots.Config.DigestSize;
		var digest = random.NextBytes(size * 2);
		digest[size - 1] = 0;
		var signature = wots.SignDigest(keys.PrivateKey, digest.AsSpan(0, size));
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, digest.AsSpan(0, size)), Is.True, "The signature did not verify its own digest");

		// Verify an empty digest, a digest one byte shorter or longer and a digest of twice the length
		foreach (var length in new[] { 0, size - 1, size + 1, size * 2 })
			Assert.That(() => wots.VerifyDigest(signature, keys.PublicKey, digest.AsSpan(0, length)), Throws.ArgumentException,
				$"A {length}-byte digest was not refused");
	}

	/// <summary>Checks that a signature stops verifying when any bit of its digest is inverted.</summary>
	[Test]
	public void VerifyDigest_AnyDigestBitFlipped_ReturnsFalse(
		[Values(CHF.SHA2_256, CHF.Blake2b_160, CHF.SHA2_512)] CHF algorithm,
		[Values(1, 3, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest of the scheme's digest length
		var wots = new WOTS(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var digest = random.NextBytes(wots.Config.DigestSize);
		var signature = wots.SignDigest(keys.PrivateKey, digest);
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, digest), Is.True, "The signature did not verify its own digest");

		// Verify against each digest with one bit inverted
		for (var bit = 0; bit < digest.Length * 8; bit++) {
			var altered = (byte[])digest.Clone();
			altered[bit / 8] ^= (byte)(0x80 >> (bit % 8));
			Assert.That(wots.VerifyDigest(signature, keys.PublicKey, altered), Is.False, $"The signature verified the digest with bit {bit} inverted");
		}
	}

	/// <summary>Checks that a signature stops verifying when any one of its bytes is altered.</summary>
	[Test]
	public void VerifyDigest_AnySignatureByteAltered_ReturnsFalse(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)] CHF algorithm,
		[Values(4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest
		var wots = new WOTS(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var digest = random.NextBytes(wots.Config.DigestSize);
		var signature = wots.SignDigest(keys.PrivateKey, digest);
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, digest), Is.True, "The unaltered signature did not verify");

		// Alter each byte in turn, verify, then restore it
		for (var row = 0; row < signature.GetLength(0); row++) {
			for (var column = 0; column < signature.GetLength(1); column++) {
				signature[row, column] ^= 1;
				Assert.That(wots.VerifyDigest(signature, keys.PublicKey, digest), Is.False, $"The signature verified with row {row}, byte {column} altered");
				signature[row, column] ^= 1;
			}
		}
	}

	/// <summary>Checks that a signature does not verify under the public key of another one-time key.</summary>
	[Test]
	public void VerifyDigest_OtherPublicKey_ReturnsFalse(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest under one key
		var wots = new WOTS(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var digest = random.NextBytes(wots.Config.DigestSize);
		var signature = wots.SignDigest(keys.PrivateKey, digest);
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, digest), Is.True, "The signature did not verify under its own key");

		// Verify it under the public key of another key
		var otherKeys = wots.GenerateKeys(random.NextBytes(32));
		Assert.That(wots.VerifyDigest(signature, otherKeys.PublicKey, digest), Is.False, "The signature verified under another key");
	}

	#endregion

	#region Parameters And Key Generators

	/// <summary>Checks that a Winternitz parameter outside 1 to 16 is refused as an argument out of range, zero included.</summary>
	[Test]
	public void Constructor_WinternitzParameterOutOfRange_Throws([Values(-1, 0, 17, 32)] int w) {
		Assert.That(() => new WOTS(w), Throws.TypeOf<ArgumentOutOfRangeException>(), "The scheme");
		Assert.That(() => new WOTS.Configuration(w, CHF.SHA2_256, false), Throws.TypeOf<ArgumentOutOfRangeException>(), "The configuration");
	}

	/// <summary>
	/// Checks that a key generator has to give rows of exactly the digest size. The generator gives the odd length for the first row only,
	/// so that a scheme which copied it would write within the key.
	/// </summary>
	[Test]
	public void GenerateKeys_GeneratorRowOfOtherLength_Throws(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)] CHF algorithm,
		[Values(-64, -1, 1, 32)] int lengthDifference,
		[Values] bool optimized) {
		// Generate with a first row of another length
		var wots = new WOTS(4, algorithm, optimized);
		var rowLength = Math.Max(0, wots.Config.DigestSize + lengthDifference);
		Assert.That(() => wots.GenerateKeys(row => new byte[row == 0 ? rowLength : wots.Config.DigestSize]), Throws.ArgumentException);

		// Generate with no first row at all
		Assert.That(() => wots.GenerateKeys(row => row == 0 ? null : new byte[wots.Config.DigestSize]), Throws.ArgumentException);
	}

	/// <summary>Checks that a generator which gives rows of the digest size makes a key that signs and verifies, with those rows as its private key.</summary>
	[Test]
	public void GenerateKeys_GeneratorRowsOfDigestSize_MakeAWorkingKey(
		[Values(CHF.SHA2_256, CHF.Blake2b_160)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Generate a key from rows drawn here
		var wots = new WOTS(w, algorithm, optimized);
		var random = new Random(31337);
		var rows = Enumerable.Range(0, wots.Config.KeySize.Length).Select(_ => random.NextBytes(wots.Config.DigestSize)).ToArray();
		var keys = wots.GenerateKeys(row => rows[row]);
		for (var row = 0; row < rows.Length; row++)
			Assert.That(keys.PrivateKey.GetRow(row).ToArray(), Is.EqualTo(rows[row]), $"Private row {row}");

		// Sign and verify with it
		var digest = random.NextBytes(wots.Config.DigestSize);
		Assert.That(wots.VerifyDigest(wots.SignDigest(keys.PrivateKey, digest), keys.PublicKey, digest), Is.True);
	}

	#endregion

	#region Rows And Digits

	/// <summary>
	/// Checks that a key has one digit for every w bits of the digest, whatever the digest size, and as many checksum digits as the largest
	/// checksum needs, worked out here by counting.
	/// </summary>
	[Test]
	public void Configuration_AnyDigestSize_HasADigitForEveryDigestBit(
		[Values(CHF.Blake2b_128, CHF.Blake2b_160, CHF.SHA2_256, CHF.SHA2_512)] CHF algorithm,
		[Range(1, 16)] int w) {
		// Count the digits that cover the digest, the last of which may hold fewer than w bits
		var config = new WOTS.Configuration(w, algorithm, false);
		var digestBits = Hashers.GetDigestSizeBytes(algorithm) * 8;
		var signatureDigits = 0;
		while (signatureDigits * w < digestBits)
			signatureDigits++;

		// Count the digits of the largest checksum, every signature digit at zero
		var largestChecksum = (long)signatureDigits * ((1 << w) - 1);
		var checksumDigits = 1;
		while (largestChecksum >= 1L << (w * checksumDigits))
			checksumDigits++;

		// Compare the configuration
		Assert.That(config.SignatureDigits, Is.EqualTo(signatureDigits), "Signature digits");
		Assert.That(config.ChecksumDigits, Is.EqualTo(checksumDigits), "Checksum digits");
		Assert.That(config.KeySize.Length, Is.EqualTo(signatureDigits + checksumDigits), "Key rows");
		Assert.That(config.PublicKeySize.Length, Is.EqualTo(signatureDigits + checksumDigits), "Public key rows");
		Assert.That(config.SignatureSize.Length, Is.EqualTo(signatureDigits + checksumDigits), "Signature rows");
		Assert.That(new WOTS.Configuration(w, algorithm, true).PublicKeySize.Length, Is.EqualTo(1), "Hashed public key rows");
	}

	/// <summary>
	/// Checks that a key generated from a seed gives every row its own input, the row number in one byte below row 256 and in two bytes,
	/// little endian, from row 256 on, followed by the seed. Keys of more than 256 rows come from w = 1, and from w = 2 with a 512-bit hash.
	/// </summary>
	[Test]
	public void GenerateKeys_SeedForKeyOfManyRows_GivesEveryRowItsOwnInput(
		[Values(CHF.SHA2_256, CHF.SHA2_512)] CHF algorithm,
		[Values(1, 2, 4)] int w) {
		// Generate a key from a seed
		var wots = new WOTS(w, algorithm, false);
		var seed = new Random(31337).NextBytes(40);
		var keys = wots.GenerateKeys(seed);

		// Work out every row from its row number and the seed
		var rows = keys.PrivateKey.GetLength(0);
		for (var row = 0; row < rows; row++) {
			var rowNumber = row < 256 ? new[] { (byte)row } : new[] { (byte)row, (byte)(row >> 8) };
			var expected = Hashers.Iterate(algorithm, Tools.Array.Concat<byte>(rowNumber, seed), 2);
			Assert.That(keys.PrivateKey.GetRow(row).ToArray(), Is.EqualTo(expected), $"Row {row} of {rows}");
		}

		// No two rows are the same
		var distinct = new HashSet<byte[]>(ByteArrayEqualityComparer.Instance);
		for (var row = 0; row < rows; row++)
			Assert.That(distinct.Add(keys.PrivateKey.GetRow(row).ToArray()), Is.True, $"Row {row} repeats an earlier row");
	}

	/// <summary>
	/// Checks that a w = 1 signature cannot be turned into a signature of another digest. Each digest bit of one reveals its private row,
	/// so with the first checksum-many digest bits at one a forger clears a later digest bit, hashes its row once, and fills the checksum
	/// rows that change from the revealed rows. That forgery verified while the checksum rows repeated the first private rows.
	/// </summary>
	[Test]
	public void VerifyDigest_W1ChecksumRowsTakenFromDigestRows_ReturnsFalse([Values(CHF.SHA2_256, CHF.SHA2_512)] CHF algorithm) {
		// Sign a digest whose first checksum-many bits are one
		var wots = new WOTS(1, algorithm, false);
		var keys = wots.GenerateKeys(new byte[] { 9, 9, 9 });
		var checksumDigits = wots.Config.ChecksumDigits;
		var digest = new Random(31337).NextBytes(wots.Config.DigestSize);
		for (var bit = 0; bit < checksumDigits; bit++)
			digest[bit / 8] |= (byte)(0x80 >> (bit % 8));
		var signature = wots.SignDigest(keys.PrivateKey, digest);
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, digest), Is.True, "The genuine signature did not verify");

		// Clear the first later digest bit that is one, which raises the checksum by one
		int Bit(byte[] bytes, int index) => (bytes[index / 8] >> (7 - index % 8)) & 1;
		long Checksum(byte[] bytes) => Enumerable.Range(0, wots.Config.SignatureDigits).Sum(index => 1 - Bit(bytes, index));
		var forgedDigest = (byte[])digest.Clone();
		var cleared = Enumerable.Range(checksumDigits, wots.Config.SignatureDigits - checksumDigits).First(index => Bit(digest, index) == 1);
		forgedDigest[cleared / 8] ^= (byte)(0x80 >> (cleared % 8));

		// Forge the signature from the genuine one, the row of each checksum bit that changes taken from the digest row of that number
		var forged = (byte[,])signature.Clone();
		forged.SetRow(cleared, Hashers.Hash(algorithm, signature.GetRow(cleared)));
		var checksum = Checksum(digest);
		var forgedChecksum = Checksum(forgedDigest);
		for (var bit = 0; bit < checksumDigits; bit++) {
			var newBit = (forgedChecksum >> bit) & 1;
			if (((checksum >> bit) & 1) != newBit) {
				var revealedRow = signature.GetRow(bit);
				forged.SetRow(wots.Config.SignatureDigits + bit, newBit == 1 ? revealedRow : Hashers.Hash(algorithm, revealedRow));
			}
		}
		Assert.That(wots.VerifyDigest(forged, keys.PublicKey, forgedDigest), Is.False, "A signature forged from the genuine one verified");
	}

	#endregion

}
