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

	/// <summary>The length of the messages that tests sign where the length does not matter, since W-OTS# signs a message of any length.</summary>
	private const int MessageLength = 100;

	[Test]
	public void SigVerify_All_0(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTSSharp(w, algorithm, optimized);
		var message = Tools.Array.Gen<byte>(wots.Config.DigestSize, 0);
		var key = wots.GenerateKeys();
		Assert.That(wots.VerifyDigest(wots.SignDigest(key.PrivateKey, message), key.PublicKey, message), Is.True);
	}

	[Test]
	public void SigVerify_All_1(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Range(1, 8)] int w,
		[Values] bool optimized) {
		var wots = new WOTSSharp(w, algorithm, optimized);
		var message = Tools.Array.Gen<byte>(wots.Config.DigestSize, 1);
		var key = wots.GenerateKeys();
		Assert.That(wots.VerifyDigest(wots.SignDigest(key.PrivateKey, message), key.PublicKey, message), Is.True);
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

	/// <summary>
	/// Checks that a key gives one message the same signature each time, so that signing again never signs a second salted value with the
	/// one-time key, and that the signature verifies.
	/// </summary>
	[Test]
	public void SignDigest_RepeatedForOneMessage_GivesTheSameSignature(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign one message repeatedly under one key, and with another instance of the scheme
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var message = random.NextBytes(MessageLength);
		var signature = wots.SignDigest(keys.PrivateKey, message);
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, message), Is.True, "The signature did not verify");
		for (var iteration = 1; iteration < SigningIterations; iteration++)
			Assert.That(wots.SignDigest(keys.PrivateKey, message), Is.EqualTo(signature), $"Signature {iteration} of the message differs");
		Assert.That(new WOTSSharp(w, algorithm, optimized).SignDigest(keys.PrivateKey, message), Is.EqualTo(signature), "Another instance signed differently");
	}

	/// <summary>
	/// Checks that the salt in the last row of a signature is the hash of the private key followed by the message, so that it differs for
	/// every message and key and only the key's holder can compute it, and that signing with that salt gives the same signature.
	/// </summary>
	[Test]
	public void SignDigest_AnyMessage_SaltsWithTheHashOfKeyAndMessage(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w) {
		// Sign two messages under one key and one message under another key
		var wots = new WOTSSharp(w, algorithm, false);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var otherKeys = wots.GenerateKeys(random.NextBytes(32));
		var message = random.NextBytes(MessageLength);
		var otherMessage = random.NextBytes(MessageLength);
		byte[] Salt(byte[,] signature) => signature.GetRow(wots.Config.SignatureSize.Length - 1).ToArray();
		var signature = wots.SignDigest(keys.PrivateKey, message);

		// The salt is the hash of key and message, and signing with it gives the same signature
		var expectedSalt = Hashers.Hash(algorithm, Tools.Array.Concat<byte>(keys.PrivateKey.ToFlatArray(), message));
		Assert.That(Salt(signature), Is.EqualTo(expectedSalt), "The salt is not the hash of the key and the message");
		Assert.That(wots.SignDigest(keys.PrivateKey, message, expectedSalt), Is.EqualTo(signature), "Signing with the derived salt differs");

		// Another message or another key takes another salt
		Assert.That(Salt(wots.SignDigest(keys.PrivateKey, otherMessage)), Is.Not.EqualTo(Salt(signature)), "Another message took the same salt");
		Assert.That(Salt(wots.SignDigest(otherKeys.PrivateKey, message)), Is.Not.EqualTo(Salt(signature)), "Another key took the same salt");
	}

	/// <summary>Checks that a caller's salt makes the signature repeatable, and that another salt gives another signature that also verifies.</summary>
	[Test]
	public void SignDigest_WithCallerSalt_IsRepeatable(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a message twice with one salt
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var message = random.NextBytes(MessageLength);
		var salt = random.NextBytes(wots.Config.DigestSize);
		var signature = wots.SignDigest(keys.PrivateKey, message, salt);
		Assert.That(wots.SignDigest(keys.PrivateKey, message, salt), Is.EqualTo(signature), "The same salt gave another signature");
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, message), Is.True, "The salted signature did not verify");

		// Sign it with another salt
		var otherSignature = wots.SignDigest(keys.PrivateKey, message, random.NextBytes(wots.Config.DigestSize));
		Assert.That(otherSignature, Is.Not.EqualTo(signature), "Another salt gave the same signature");
		Assert.That(wots.VerifyDigest(otherSignature, keys.PublicKey, message), Is.True, "The signature with another salt did not verify");
	}

	#endregion

	#region Message Lengths And Rejected Signatures

	/// <summary>
	/// Checks that W-OTS# signs and verifies a message of any length, the empty message, messages around the length of its hash and a long
	/// message included, with a derived salt and with a caller's salt.
	/// </summary>
	[Test]
	public void SignDigest_MessageOfAnyLength_SignsAndVerifies(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign an empty message, messages one byte shorter than the hash, as long and one byte longer, twice as long and a long one
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var size = wots.Config.DigestSize;
		foreach (var length in new[] { 0, 1, size - 1, size, size + 1, size * 2, 1000 }) {
			var message = random.NextBytes(length);
			var salt = random.NextBytes(size);
			Assert.That(wots.VerifyDigest(wots.SignDigest(keys.PrivateKey, message), keys.PublicKey, message), Is.True, $"A {length}-byte message did not verify");
			Assert.That(wots.VerifyDigest(wots.SignDigest(keys.PrivateKey, message, salt), keys.PublicKey, message), Is.True,
				$"A {length}-byte message with a caller's salt did not verify");
		}
	}

	/// <summary>Checks that signing refuses a salt whose length differs from the digest size of the scheme's hash, which a salt row holds.</summary>
	[Test]
	public void SignDigest_SaltOfOtherLength_Throws([Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm, [Values(-1, 1)] int lengthDifference) {
		// Sign a message with a salt that is one byte shorter or longer
		var wots = new WOTSSharp(4, algorithm, true);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var message = random.NextBytes(MessageLength);
		var salt = random.NextBytes(wots.Config.DigestSize + lengthDifference);
		Assert.That(() => wots.SignDigest(keys.PrivateKey, message, salt), Throws.ArgumentException);
	}

	/// <summary>
	/// Checks that a signature does not verify the message cut short or extended, to nothing, by one byte or by a copy of itself, so that the
	/// salted hash covers every byte of the message and its length.
	/// </summary>
	[Test]
	public void VerifyDigest_MessageCutOrExtended_ReturnsFalse(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a message that ends in a zero byte, so that cutting that byte off leaves the same bytes a zero-padded digest would have
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var message = random.NextBytes(MessageLength);
		message[^1] = 0;
		var signature = wots.SignDigest(keys.PrivateKey, message);
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, message), Is.True, "The signature did not verify its own message");

		// Verify the message cut to nothing and by one byte, and extended by a zero byte and by a copy of itself
		var variants = new[] { Array.Empty<byte>(), message[..^1], message.Append((byte)0).ToArray(), message.Concat(message).ToArray() };
		foreach (var variant in variants)
			Assert.That(wots.VerifyDigest(signature, keys.PublicKey, variant), Is.False, $"The signature verified a {variant.Length}-byte variant of the message");
	}

	/// <summary>Checks that a signature stops verifying when any bit of its message is inverted.</summary>
	[Test]
	public void VerifyDigest_AnyMessageBitFlipped_ReturnsFalse(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 3, 4, 8)] int w,
		[Values] bool optimized) {
		// Sign a message twice the length of the hash
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var message = random.NextBytes(wots.Config.DigestSize * 2);
		var signature = wots.SignDigest(keys.PrivateKey, message);
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, message), Is.True, "The signature did not verify its own message");

		// Verify against each message with one bit inverted
		for (var bit = 0; bit < message.Length * 8; bit++) {
			var altered = (byte[])message.Clone();
			altered[bit / 8] ^= (byte)(0x80 >> (bit % 8));
			Assert.That(wots.VerifyDigest(signature, keys.PublicKey, altered), Is.False, $"The signature verified the message with bit {bit} inverted");
		}
	}

	/// <summary>Checks that a signature stops verifying when any one of its bytes is altered, the bytes of its salt row included.</summary>
	[Test]
	public void VerifyDigest_AnySignatureByteAltered_ReturnsFalse(
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(4, 8)] int w,
		[Values] bool optimized) {
		// Sign a message
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var message = random.NextBytes(MessageLength);
		var signature = wots.SignDigest(keys.PrivateKey, message);
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, message), Is.True, "The unaltered signature did not verify");

		// Alter each byte in turn, verify, then restore it
		for (var row = 0; row < signature.GetLength(0); row++) {
			for (var column = 0; column < signature.GetLength(1); column++) {
				signature[row, column] ^= 1;
				Assert.That(wots.VerifyDigest(signature, keys.PublicKey, message), Is.False, $"The signature verified with row {row}, byte {column} altered");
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
		// Sign a message under one key
		var wots = new WOTSSharp(w, algorithm, optimized);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var message = random.NextBytes(MessageLength);
		var signature = wots.SignDigest(keys.PrivateKey, message);
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, message), Is.True, "The signature did not verify under its own key");

		// Verify it under the public key of another key
		var otherKeys = wots.GenerateKeys(random.NextBytes(32));
		Assert.That(wots.VerifyDigest(signature, otherKeys.PublicKey, message), Is.False, "The signature verified under another key");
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
		var message = random.NextBytes(MessageLength);
		Assert.That(wots.VerifyDigest(wots.SignDigest(keys.PrivateKey, message), keys.PublicKey, message), Is.True);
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
		var config = new WOTSSharp.Configuration(w, algorithm, false);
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
		Assert.That(config.SignatureSize.Length, Is.EqualTo(signatureDigits + checksumDigits + 1), "Signature rows");
		Assert.That(new WOTSSharp.Configuration(w, algorithm, true).PublicKeySize.Length, Is.EqualTo(1), "Hashed public key rows");
	}

	#endregion

	#region Salted Message Hash

	/// <summary>
	/// Checks that W-OTS# signs the hash of the salt followed by the message itself, whatever the length of its hash and of the message. The
	/// signature is worked out here, the salt as the hash of the key and the message, the salted hash as the hash of the salt and the
	/// message, then the plain W-OTS signature of the salted hash followed by the salt.
	/// </summary>
	[Test]
	public void SignDigest_AnyMessage_SignsTheHashOfSaltAndMessage(
		[Values(CHF.Blake2b_128, CHF.Blake2b_160, CHF.SHA2_256, CHF.SHA2_512)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values(0, 16, 100)] int messageLength) {
		// Sign a message
		var wots = new WOTSSharp(w, algorithm, false);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var message = random.NextBytes(messageLength);
		var signature = wots.SignDigest(keys.PrivateKey, message);

		// Work out the salt and the salted hash, which has the length of the scheme's own hash
		var salt = Hashers.Hash(algorithm, Tools.Array.Concat<byte>(keys.PrivateKey.ToFlatArray(), message));
		var saltedHash = Hashers.Hash(algorithm, Tools.Array.Concat<byte>(salt, message));

		// The signature is the plain W-OTS signature of the salted hash, followed by the salt
		var plainSignature = new WOTS(w, algorithm, false).SignDigest(keys.PrivateKey, saltedHash);
		var rows = signature.GetLength(0);
		Assert.That(rows, Is.EqualTo(plainSignature.GetLength(0) + 1), "Signature rows");
		for (var row = 0; row < rows - 1; row++)
			Assert.That(signature.GetRow(row).ToArray(), Is.EqualTo(plainSignature.GetRow(row).ToArray()), $"Row {row}");
		Assert.That(signature.GetRow(rows - 1).ToArray(), Is.EqualTo(salt), "Salt row");
		Assert.That(wots.VerifyDigest(signature, keys.PublicKey, message), Is.True, "The signature did not verify");
	}

	/// <summary>Checks that signing a message signs the message itself, as its message digest, and that the signature verifies the message.</summary>
	[Test]
	public void Sign_AnyMessage_SignsTheMessageItself([Values(CHF.Blake2b_128, CHF.Blake2b_160, CHF.SHA2_256, CHF.SHA2_512)] CHF algorithm) {
		// Sign a message, and the message as a digest
		var wots = new WOTSSharp(4, algorithm, true);
		var random = new Random(31337);
		var keys = wots.GenerateKeys(random.NextBytes(32));
		var message = random.NextBytes(MessageLength);
		var signature = wots.Sign(keys.PrivateKey, message);
		Assert.That(wots.ComputeMessageDigest(message), Is.EqualTo(message), "The message digest is not the message");
		Assert.That(signature, Is.EqualTo(wots.SignDigest(keys.PrivateKey, message)), "Signing the message differs from signing it as a digest");
		Assert.That(wots.Verify(signature, keys.PublicKey, message), Is.True, "The signature did not verify the message");
	}

	/// <summary>
	/// Checks that a W-OTS# configuration and the copy that a scheme keeps take the message itself as its message digest, through
	/// <see cref="CHF.ConcatBytes"/> of no fixed length, while chains and salt keep the digest size of their own hash, and that a W-OTS
	/// configuration signs the digest of its own hash.
	/// </summary>
	[Test]
	public void Configuration_AnyHashFunction_SignsTheMessageItself(
		[Values(CHF.Blake2b_128, CHF.Blake2b_160, CHF.SHA2_256, CHF.SHA2_512)] CHF algorithm,
		[Values] bool optimized) {
		// Compare the configuration and the scheme's copy of it
		var config = new WOTSSharp.Configuration(4, algorithm, optimized);
		var digestSize = Hashers.GetDigestSizeBytes(algorithm);
		foreach (var (name, actual) in new[] { ("configuration", (OTSConfig)config), ("scheme", new WOTSSharp(config).Config) }) {
			Assert.That(actual.MessageDigestHashFunction, Is.EqualTo(CHF.ConcatBytes), $"Message digest hash function of the {name}");
			Assert.That(actual.MessageDigestSize, Is.Zero, $"Message digest size of the {name}");
			Assert.That(actual.HashFunction, Is.EqualTo(algorithm), $"Hash function of the {name}");
			Assert.That(actual.DigestSize, Is.EqualTo(digestSize), $"Digest size of the {name}");
			Assert.That(actual.SignatureSize.Width, Is.EqualTo(digestSize), $"Signature row width of the {name}");
		}

		// A W-OTS configuration signs the digest of its own hash
		var plain = new WOTS(4, algorithm, optimized).Config;
		Assert.That(plain.MessageDigestHashFunction, Is.EqualTo(algorithm), "Message digest hash function of W-OTS");
		Assert.That(plain.MessageDigestSize, Is.EqualTo(digestSize), "Message digest size of W-OTS");
	}

	#endregion

}
