// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using NUnit.Framework;
namespace Sphere10.Framework.Tests;

[TestFixture]
public class WOTSSharpTests {

	/// <summary>The number of signatures that each repeated signing test makes with one scheme instance.</summary>
	private const int SigningIterations = 32;

	[Test]
	public void SigVerify_All_0(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTSSharp(w, algorithm, optimized);
		var digest = Tools.Array.Gen<byte>(wots.Config.DigestSize, 0);
		var key = wots.GenerateKeys();
		Assert.That(wots.VerifyDigest(wots.SignDigest(key.PrivateKey, digest), key.PublicKey, digest), Is.True);
	}

	[Test]
	public void SigVerify_All_1(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTSSharp(w, algorithm, optimized);
		var digest = Tools.Array.Gen<byte>(wots.Config.DigestSize, 1);
		var key = wots.GenerateKeys();
		Assert.That(wots.VerifyDigest(wots.SignDigest(key.PrivateKey, digest), key.PublicKey, digest), Is.True);
	}

	[Test]
	public void SigVerify_1(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTSSharp(w, algorithm, optimized);
		var key = wots.GenerateKeys();
		var message = System.Text.Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog");
		var sig = wots.Sign(key.PrivateKey, message);
		Assert.That(wots.Verify(sig, key.PublicKey, message), Is.True);
	}

	[Test]
	public void SigVerify_Fail(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTSSharp(w, algorithm, optimized);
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
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTSSharp(w, algorithm, optimized);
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
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign and verify through one scheme instance, starting with an empty message
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		for (var iteration = 0; iteration < SigningIterations; iteration++) {
			var keys = wots.GenerateKeys(random.NextBytes(32));
			var message = random.NextBytes(iteration * 16);
			var signature = wots.Sign(keys.PrivateKey, message);
			Assert.That(wots.Verify(signature, keys.PublicKey, message), Is.True, $"Signature {iteration} over a {message.Length}-byte message did not verify");
		}
	}

	/// <summary>Checks that a key gives one digest a different signature each time, as each signature draws a new salt, and that every one verifies.</summary>
	[Test]
	public void SignDigest_RepeatedForOneDigest_GivesDistinctSignaturesThatVerify(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign one digest repeatedly under one key
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var digest = random.NextBytes(wots.Config.DigestSize);
		var signatures = Enumerable.Range(0, SigningIterations).Select(_ => wots.SignDigest(keys.PrivateKey, digest)).ToArray();

		// Every signature verifies and no two are the same
		foreach (var signature in signatures)
			Assert.That(wots.VerifyDigest(signature, keys.PublicKey, digest), Is.True, "A signature did not verify");
		Assert.That(signatures.Select(signature => signature.ToFlatArray().ToHexString()), Is.Unique, "Two signatures of the digest are the same");
	}

	/// <summary>Checks that a caller's salt makes the signature repeatable, and that another salt gives another signature that also verifies.</summary>
	[Test]
	public void SignDigest_WithCallerSalt_IsRepeatable(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest twice with one salt
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var digest = random.NextBytes(wots.Config.DigestSize);
		var salt = random.NextBytes(wots.Config.DigestSize);
		var signature = wots.SignDigest(keys.PrivateKey, digest, salt);
		Assert.That(wots.SignDigest(keys.PrivateKey, digest, salt), Is.EqualTo(signature), "The same salt gave another signature");
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, digest), Is.True, "The salted signature did not verify");

		// Sign it with another salt
		var otherSignature = wots.SignDigest(keys.PrivateKey, digest, random.NextBytes(wots.Config.DigestSize));
		Assert.That(otherSignature, Is.Not.EqualTo(signature), "Another salt gave the same signature");
		Assert.That(wots.VerifyDigest(otherSignature, keys.PublicKey, digest), Is.True, "The signature with another salt did not verify");
	}

	#endregion

	#region Rejected Digests And Signatures

	/// <summary>
	/// Checks that signing refuses a digest of any length other than the scheme's digest length, the empty digest included, with a new salt
	/// and with a caller's salt of the digest's own length.
	/// </summary>
	[Test]
	public void SignDigest_DigestOfOtherLength_Throws(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest of the scheme's digest length
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var size = wots.Config.DigestSize;
		var digest = random.NextBytes(size * 2);
		var salt = random.NextBytes(size * 2);
		Assert.That(() => wots.SignDigest(keys.PrivateKey, digest.AsSpan(0, size)), Throws.Nothing, "A digest of the scheme's length was refused");
		Assert.That(() => wots.SignDigest(keys.PrivateKey, digest.AsSpan(0, size), salt.AsSpan(0, size)), Throws.Nothing,
			"A salted digest of the scheme's length was refused");

		// Sign an empty digest, a digest one byte shorter or longer and a digest of twice the length
		foreach (var length in new[] { 0, size - 1, size + 1, size * 2 }) {
			Assert.That(() => wots.SignDigest(keys.PrivateKey, digest.AsSpan(0, length)), Throws.ArgumentException, $"A {length}-byte digest was not refused");
			Assert.That(() => wots.SignDigest(keys.PrivateKey, digest.AsSpan(0, length), salt.AsSpan(0, length)), Throws.ArgumentException,
				$"A {length}-byte digest with a salt of its length was not refused");
		}
	}

	/// <summary>Checks that signing refuses a salt whose length differs from the length of the digest.</summary>
	[Test]
	public void SignDigest_SaltOfOtherLength_Throws([Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm, [Values(-1, 1)] int lengthDifference) {
		// Sign a digest with a salt that is one byte shorter or longer
		var wots = new WOTSSharp(4, algorithm, true);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var digest = random.NextBytes(wots.Config.DigestSize);
		var salt = random.NextBytes(wots.Config.DigestSize + lengthDifference);
		Assert.That(() => wots.SignDigest(keys.PrivateKey, digest, salt), Throws.ArgumentException);
	}

	/// <summary>Checks that verification refuses a digest of any length other than the scheme's digest length, the empty digest included.</summary>
	[Test]
	public void VerifyDigest_DigestOfOtherLength_Throws(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest of the scheme's digest length that ends in a zero byte
		var wots = new WOTSSharp(w, algorithm, optimized);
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
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 3, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest of the scheme's digest length
		var wots = new WOTSSharp(w, algorithm, optimized);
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

	/// <summary>Checks that a signature stops verifying when any one of its bytes is altered, the bytes of its salt row included.</summary>
	[Test]
	public void VerifyDigest_AnySignatureByteAltered_ReturnsFalse(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest
		var wots = new WOTSSharp(w, algorithm, optimized);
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
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a digest under one key
		var wots = new WOTSSharp(w, algorithm, optimized);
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
		Assert.That(() => new WOTSSharp(w), Throws.TypeOf<ArgumentOutOfRangeException>(), "The scheme");
		Assert.That(() => new WOTSSharp.Configuration(w, CHF.SHA2_256, false), Throws.TypeOf<ArgumentOutOfRangeException>(), "The configuration");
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
		var wots = new WOTSSharp(4, algorithm, optimized);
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
		var wots = new WOTSSharp(w, algorithm, optimized);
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

}
