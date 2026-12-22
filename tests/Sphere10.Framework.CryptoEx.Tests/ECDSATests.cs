// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;
using Sphere10.Framework.CryptoEx.EC;

namespace Sphere10.Framework.CryptoEx.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ECDSATests {
	private const string InvalidDerSignature = "Invalid DER Signature";
	private const string InvalidRAndSSignature = "Invalid R and S Signature";

	/// <summary>The number of signatures that each repeated signing test makes with one scheme instance.</summary>
	private const int SigningIterations = 64;

	public static byte[] CanonicalizeSig(BigInteger order, byte[] sig) {
		var rs = DerSig_To_R_And_S(sig);
		if (!IsLowS(order, rs[1])) {
			rs[1] = order.Subtract(rs[1]);
			return R_And_S_To_DerSig(rs);
		}
		return sig;
	}

	[Test, Repeat(64)]
	[TestCase(ECDSAKeyType.SECP256K1)]
	[TestCase(ECDSAKeyType.SECP384R1)]
	[TestCase(ECDSAKeyType.SECP521R1)]
	[TestCase(ECDSAKeyType.SECT283K1)]
	public void SignVerify_Basic(ECDSAKeyType keyType) {
		var ecdsa = new ECDSA(keyType);
		var secret = new byte[] { 0, 1, 2, 3, 4 }; // deterministic secret
		var privateKey = ecdsa.GeneratePrivateKey(secret);
		var publicKey = ecdsa.DerivePublicKey(privateKey);
		var message = Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog");
		var sig = ecdsa.Sign(privateKey, message);
		Assert.That(ecdsa.Verify(sig, message, publicKey), Is.True);
	}

	[Test]
	public void Traits_AreStatelessECDSAWithIES() {
		var ecdsa = new ECDSA(ECDSAKeyType.SECP256K1);
		Assert.That(ecdsa.Traits, Is.EqualTo(DigitalSignatureSchemeTraits.Stateless | DigitalSignatureSchemeTraits.ECDSA | DigitalSignatureSchemeTraits.SupportsIES));
	}

	[Test]
	[TestCase(ECDSAKeyType.SECP256K1)]
	[TestCase(ECDSAKeyType.SECP384R1)]
	[TestCase(ECDSAKeyType.SECP521R1)]
	[TestCase(ECDSAKeyType.SECT283K1)]
	public void IsPublicKey(ECDSAKeyType keyType) {
		var ecdsa = new ECDSA(keyType);
		var secret = new byte[] { 0, 1, 2, 3, 4 }; // deterministic secret
		var privateKey = ecdsa.GeneratePrivateKey(secret);
		var publicKey = ecdsa.DerivePublicKey(privateKey);
		Assert.That(ecdsa.IsPublicKey(privateKey, publicKey.RawBytes), Is.True);
	}

	[Test]
	[TestCase(ECDSAKeyType.SECP256K1)]
	[TestCase(ECDSAKeyType.SECP384R1)]
	[TestCase(ECDSAKeyType.SECP521R1)]
	[TestCase(ECDSAKeyType.SECT283K1)]
	public void VerifyThatTryParsePrivateKeyPassForGoodKeys(ECDSAKeyType keyType) {
		var ecdsa = new ECDSA(keyType);
		var privateKeyBytes = ecdsa.GeneratePrivateKey().RawBytes;
		Assert.That(ecdsa.TryParsePrivateKey(privateKeyBytes, out var privateKey), Is.True);
		Assert.That(privateKey.RawBytes, Is.EqualTo(privateKeyBytes));
	}

	[Test]
	[TestCase(new byte[] { }, ECDSAKeyType.SECP256K1)]
	[TestCase(new byte[] { 0, 0 }, ECDSAKeyType.SECP256K1)]
	[TestCase(new byte[] { }, ECDSAKeyType.SECP384R1)]
	[TestCase(new byte[] { 0, 0 }, ECDSAKeyType.SECP384R1)]
	[TestCase(new byte[] { }, ECDSAKeyType.SECP521R1)]
	[TestCase(new byte[] { 0, 0 }, ECDSAKeyType.SECP521R1)]
	[TestCase(new byte[] { }, ECDSAKeyType.SECT283K1)]
	[TestCase(new byte[] { 0, 0 }, ECDSAKeyType.SECT283K1)]
	public void VerifyThatTryParsePrivateKeyFailsEarlyForBadKeys(byte[] badRawKey, ECDSAKeyType keyType) {
		var ecdsa = new ECDSA(keyType);
		Assert.That(ecdsa.TryParsePrivateKey(badRawKey, out _), Is.False);
	}

	[Test]
	[TestCase(ECDSAKeyType.SECP256K1)]
	[TestCase(ECDSAKeyType.SECP384R1)]
	[TestCase(ECDSAKeyType.SECP521R1)]
	[TestCase(ECDSAKeyType.SECT283K1)]
	public void VerifyThatTryParsePrivateKeyFailsForValuesNotInBetweenZeroToCurveOrderMinusOne(ECDSAKeyType keyType) {
		var ecdsa = new ECDSA(keyType);
		var negativeOne = BigInteger.One.Negate();
		Assert.That(ecdsa.TryParsePrivateKey(negativeOne.ToByteArray(), out _), Is.False);
		var order = keyType.GetAttribute<KeyTypeOrderAttribute>().Value;
		Assert.That(ecdsa.TryParsePrivateKey(BigIntegerUtils.BigIntegerToBytes(order.Add(BigInteger.One), ecdsa.KeySize), out _), Is.False);
	}

	[Test]
	[TestCase(ECDSAKeyType.SECP256K1)]
	[TestCase(ECDSAKeyType.SECP384R1)]
	[TestCase(ECDSAKeyType.SECP521R1)]
	[TestCase(ECDSAKeyType.SECT283K1)]
	public void VerifyThatTryParsePublicKeyPassForGoodKeys(ECDSAKeyType keyType) {
		var ecdsa = new ECDSA(keyType);
		var privateKey = ecdsa.GeneratePrivateKey();
		var publicKeyBytes = ecdsa.DerivePublicKey(privateKey).RawBytes;
		Assert.That(ecdsa.TryParsePublicKey(publicKeyBytes, out var publicKey), Is.True);
		Assert.That(publicKey.RawBytes, Is.EqualTo(publicKeyBytes));
	}

	[Test]
	[TestCase(new byte[] { }, ECDSAKeyType.SECP256K1)]
	[TestCase(new byte[] { 0, 0 }, ECDSAKeyType.SECP256K1)]
	[TestCase(new byte[] { }, ECDSAKeyType.SECP384R1)]
	[TestCase(new byte[] { 0, 0 }, ECDSAKeyType.SECP384R1)]
	[TestCase(new byte[] { }, ECDSAKeyType.SECP521R1)]
	[TestCase(new byte[] { 0, 0 }, ECDSAKeyType.SECP521R1)]
	[TestCase(new byte[] { }, ECDSAKeyType.SECT283K1)]
	[TestCase(new byte[] { 0, 0 }, ECDSAKeyType.SECT283K1)]
	public void VerifyThatTryParsePublicKeyFailsEarlyForBadKeys(byte[] badRawKey, ECDSAKeyType keyType) {
		var ecdsa = new ECDSA(keyType);
		Assert.That(ecdsa.TryParsePublicKey(badRawKey, out _), Is.False);
	}

	//SECT283K1 excluded as it is a binary curve
	[Test]
	[TestCase(ECDSAKeyType.SECP256K1)]
	[TestCase(ECDSAKeyType.SECP384R1)]
	[TestCase(ECDSAKeyType.SECP521R1)]
	public void VerifyThatTryParsePublicKeyFailsForValuesNotInBetweenZeroToPrimeFieldMinusOne(ECDSAKeyType keyType) {
		var ecdsa = new ECDSA(keyType);
		var negativeOne = BigInteger.One.Negate();
		Assert.That(ecdsa.TryParsePublicKey(negativeOne.ToByteArray(), out _), Is.False);
		var primeField = keyType.GetAttribute<KeyTypePrimeFieldAttribute>().Value;
		Assert.That(ecdsa.TryParsePublicKey(BigIntegerUtils.BigIntegerToBytes(primeField, ecdsa.CompressedPublicKeySize), out _), Is.False);
	}

	[Test, Repeat(64)]
	[TestCase(ECDSAKeyType.SECP256K1)]
	[TestCase(ECDSAKeyType.SECP384R1)]
	[TestCase(ECDSAKeyType.SECP521R1)]
	[TestCase(ECDSAKeyType.SECT283K1)]
	public void TestSignatureMalleability_Low_S(ECDSAKeyType keyType) {
		var ecdsaNoMalleability = new ECDSA(keyType);
		var secret = new byte[] { 0, 1, 2, 3, 4 }; // deterministic secret
		var privateKey = ecdsaNoMalleability.GeneratePrivateKey(secret);
		var publicKey = ecdsaNoMalleability.DerivePublicKey(privateKey);
		var messageDigest = Hashers.Hash(CHF.SHA2_256,
			Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog"));

		var order = privateKey.Parameters.Parameters.Curve.Order;

		var ecdsaAllowMalleability = SignerUtilities.GetSigner("NONEwithECDSA");

		var secureRandom = new SecureRandom();
		byte[] ecdsaAllowMalleabilitySig;
		BigInteger[] sig;
		// generate a "High S" signature
		do {
			var parametersWithRandom = new ParametersWithRandom(privateKey.Parameters, secureRandom);
			ecdsaAllowMalleability.Init(true, parametersWithRandom);
			ecdsaAllowMalleability.BlockUpdate(messageDigest, 0, messageDigest.Length);

			ecdsaAllowMalleabilitySig = ecdsaAllowMalleability.GenerateSignature();
			sig = DerSig_To_R_And_S(ecdsaAllowMalleabilitySig);
		} while (IsLowS(order, sig[1]));

		var canonicalSig = CanonicalizeSig(order, ecdsaAllowMalleabilitySig);

		// normal ECDSA should be able to verify both the OriginalSig and CanonicalSig
		ecdsaAllowMalleability.Init(false, publicKey.Parameters);
		ecdsaAllowMalleability.BlockUpdate(messageDigest, 0, messageDigest.Length);
		Assert.That(ecdsaAllowMalleability.VerifySignature(ecdsaAllowMalleabilitySig), Is.True);

		ecdsaAllowMalleability.Init(false, publicKey.Parameters);
		ecdsaAllowMalleability.BlockUpdate(messageDigest, 0, messageDigest.Length);
		Assert.That(ecdsaAllowMalleability.VerifySignature(canonicalSig), Is.True);

		// our LowS ECDSA should be able to verify only the CanonicalSig
		Assert.That(ecdsaNoMalleability.VerifyDigest(ecdsaAllowMalleabilitySig, messageDigest, publicKey), Is.False);
		Assert.That(ecdsaNoMalleability.VerifyDigest(canonicalSig, messageDigest, publicKey), Is.True);
	}

	[Test]
	[TestCase("0x0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000")]
	[TestCase("0x30220220000000000000000000000000000000000000000000000000000000000000000000")]
	[TestCase("0x3024021077777777777777777777777777777777020a7777777777777777777777777777777701")]
	[TestCase("0x302403107777777777777777777777777777777702107777777777777777777777777777777701")]
	[TestCase("0x302402107777777777777777777777777777777703107777777777777777777777777777777701")]
	[TestCase("0x3014020002107777777777777777777777777777777701")]
	[TestCase("0x3014021077777777777777777777777777777777020001")]
	[TestCase("302402107777777777777777777777777777777702108777777777777777777777777777777701")]
	public void TestSignatureMalleability_Invalid_Strict_DER(string badDerSig) {
		var invalidBip66Der = badDerSig.ToHexByteArray();
		Assert.That(CustomDsaEncoding.IsValidSignatureEncoding(invalidBip66Der), Is.False);
	}

	[Test]
	[TestCase("302502107777777777777777777777777777777702110087777777777777777777777777777777")]
	public void TestSignatureMalleability_Valid_Strict_DER(string goodDerSig) {
		var validBip66Der = goodDerSig.ToHexByteArray();
		Assert.That(CustomDsaEncoding.IsValidSignatureEncoding(validBip66Der), Is.True);
	}

	#region Repeated Signing

	/// <summary>Checks that every signature verifies when one scheme instance signs messages of growing length, each under a fresh key.</summary>
	[Test]
	public void SignVerify_RepeatedWithOneScheme_EverySignatureVerifies([Values] ECDSAKeyType keyType, [Values(CHF.SHA2_256, CHF.SHA2_512)] CHF digestCHF) {
		// Sign and verify through one scheme instance, starting with an empty message
		var ecdsa = new ECDSA(keyType, digestCHF);
		var random = new Random(31337);
		for (var iteration = 0; iteration < SigningIterations; iteration++) {
			var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
			var message = random.NextBytes(iteration * 16);
			var signature = ecdsa.Sign(privateKey, message);
			Assert.That(ecdsa.Verify(signature, message, ecdsa.DerivePublicKey(privateKey)), Is.True,
				$"Signature {iteration} over a {message.Length}-byte message did not verify");
		}
	}

	/// <summary>Checks that every signature is strict DER with low R and low S values.</summary>
	[Test]
	public void SignDigest_Repeated_EncodesStrictDerWithLowRAndLowS([Values] ECDSAKeyType keyType) {
		// Sign random digests under fresh keys and decode each signature
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		for (var iteration = 0; iteration < SigningIterations; iteration++) {
			var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
			var signature = ecdsa.SignDigest(privateKey, random.NextBytes(ecdsa.MessageDigestLength));
			var rs = DerSig_To_R_And_S(signature);
			Assert.That(CustomDsaEncoding.IsValidSignatureEncoding(signature), Is.True, $"Signature {iteration} is not strict DER");
			Assert.That(rs[0].ToByteArrayUnsigned()[0], Is.LessThan(0x80), $"Signature {iteration} has a high R value");
			Assert.That(IsLowS(privateKey.Parameters.Parameters.Curve.Order, rs[1]), Is.True, $"Signature {iteration} has a high S value");
		}
	}

	/// <summary>Checks that a key gives one signature for a digest, whatever it signed in between and whichever instance signs.</summary>
	[Test]
	public void SignDigest_RepeatedForOneDigest_GivesTheSameSignature([Values] ECDSAKeyType keyType) {
		// Sign the digest once as the reference
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var digest = random.NextBytes(ecdsa.MessageDigestLength);
		var signature = ecdsa.SignDigest(privateKey, digest);

		// Sign it again after each signature over another digest
		for (var iteration = 0; iteration < SigningIterations; iteration++) {
			ecdsa.SignDigest(privateKey, random.NextBytes(ecdsa.MessageDigestLength));
			Assert.That(ecdsa.SignDigest(privateKey, digest), Is.EqualTo(signature), $"Repetition {iteration} gave another signature");
		}

		// Sign it with another instance
		Assert.That(new ECDSA(keyType).SignDigest(privateKey, digest), Is.EqualTo(signature), "Another scheme instance gave another signature");
	}

	/// <summary>Checks that a key never repeats an R value, and so a nonce, across distinct digests.</summary>
	[Test]
	public void SignDigest_RepeatedForDistinctDigests_NeverRepeatsR([Values] ECDSAKeyType keyType) {
		// Sign distinct digests under one key and collect the R values
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var rValues = Enumerable.Range(0, SigningIterations)
			.Select(_ => DerSig_To_R_And_S(ecdsa.SignDigest(privateKey, random.NextBytes(ecdsa.MessageDigestLength)))[0])
			.ToArray();

		// Expect a distinct R value for each digest
		Assert.That(rValues, Is.Unique, "The key signed two digests with the same nonce");
	}

	#endregion

	#region Digest Lengths

	/// <summary>Checks that signing refuses an empty digest.</summary>
	[Test]
	public void SignDigest_EmptyDigest_Throws([Values] ECDSAKeyType keyType) {
		// Sign an empty digest
		var ecdsa = new ECDSA(keyType);
		var privateKey = ecdsa.GeneratePrivateKey(new Random(31337).NextBytes(32));
		Assert.That(() => ecdsa.SignDigest(privateKey, ReadOnlySpan<byte>.Empty), Throws.ArgumentException);
	}

	/// <summary>Checks that an empty digest does not verify under a signature of the all-zero digest, whose number an empty digest would share.</summary>
	[Test]
	public void VerifyDigest_EmptyDigest_ReturnsFalse([Values] ECDSAKeyType keyType) {
		// Sign the all-zero digest
		var ecdsa = new ECDSA(keyType);
		var privateKey = ecdsa.GeneratePrivateKey(new Random(31337).NextBytes(32));
		var publicKey = ecdsa.DerivePublicKey(privateKey);
		var zeroDigest = new byte[ecdsa.MessageDigestLength];
		var signature = ecdsa.SignDigest(privateKey, zeroDigest);
		Assert.That(ecdsa.VerifyDigest(signature, zeroDigest, publicKey), Is.True, "The signature did not verify the all-zero digest");

		// Verify the empty digest against that signature
		Assert.That(ecdsa.VerifyDigest(signature, ReadOnlySpan<byte>.Empty, publicKey), Is.False, "The signature verified an empty digest");
	}

	/// <summary>Checks that a digest of any length from one byte signs and verifies, whatever the digest length of the scheme.</summary>
	[Test]
	public void SignDigest_NonEmptyDigestOfAnyLength_SignsAndVerifies(
		[Values] ECDSAKeyType keyType,
		[Values(1, 20, 31, 32, 33, 48, 64, 66, 128)] int digestLength) {
		// Sign a digest of the given length with a scheme whose own digests are 32 bytes long
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var publicKey = ecdsa.DerivePublicKey(privateKey);
		var digest = random.NextBytes(digestLength);
		var signature = ecdsa.SignDigest(privateKey, digest);
		Assert.That(ecdsa.VerifyDigest(signature, digest, publicKey), Is.True, "The signature did not verify its own digest");

		// Verify the digest with its first bit inverted, a bit that a digest of every length signs
		Assert.That(ecdsa.VerifyDigest(signature, WithBitFlipped(digest, 0), publicKey), Is.False, "The signature verified another digest");
	}

	/// <summary>Checks that a digest longer than the curve order is signed and verified by its leftmost order-length bits, as SEC 1 and FIPS 186 define.</summary>
	[Test]
	[TestCase(ECDSAKeyType.SECP256K1)]
	[TestCase(ECDSAKeyType.SECP384R1)]
	[TestCase(ECDSAKeyType.SECT283K1)]
	public void SignDigest_DigestLongerThanOrder_SignsItsLeftmostOrderBits(ECDSAKeyType keyType) {
		// Sign a SHA2-512 digest, which is longer than each of these curve orders
		var ecdsa = new ECDSA(keyType, CHF.SHA2_512);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var publicKey = ecdsa.DerivePublicKey(privateKey);
		var orderBits = privateKey.Parameters.Parameters.Curve.Order.BitLength;
		var digest = random.NextBytes(ecdsa.MessageDigestLength);
		var signature = ecdsa.SignDigest(privateKey, digest);

		// Invert every bit past the order length, which leaves the signature unchanged
		var tailInverted = digest;
		for (var bit = orderBits; bit < digest.Length * 8; bit++)
			tailInverted = WithBitFlipped(tailInverted, bit);
		Assert.That(ecdsa.SignDigest(privateKey, tailInverted), Is.EqualTo(signature), "Bits past the order length changed the signature");
		Assert.That(ecdsa.VerifyDigest(signature, tailInverted, publicKey), Is.True, "The signature did not verify the digest with its trailing bits inverted");

		// Invert the last bit within the order length, which changes the signature
		var lastSignedBitInverted = WithBitFlipped(digest, orderBits - 1);
		Assert.That(ecdsa.SignDigest(privateKey, lastSignedBitInverted), Is.Not.EqualTo(signature), "The last bit within the order length did not change the signature");
		Assert.That(ecdsa.VerifyDigest(signature, lastSignedBitInverted, publicKey), Is.False, "The signature verified a digest that differs within the order length");
	}

	/// <summary>Checks that a signature stops verifying when any digest bit that it signs is inverted.</summary>
	[Test]
	public void VerifyDigest_AnySignedDigestBitFlipped_ReturnsFalse([Values] ECDSAKeyType keyType, [Values(CHF.SHA2_256, CHF.SHA2_512)] CHF digestCHF) {
		// Sign a digest, whose signed bits are its leftmost bits up to the order length
		var ecdsa = new ECDSA(keyType, digestCHF);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var publicKey = ecdsa.DerivePublicKey(privateKey);
		var digest = random.NextBytes(ecdsa.MessageDigestLength);
		var signature = ecdsa.SignDigest(privateKey, digest);
		var signedBits = Math.Min(digest.Length * 8, privateKey.Parameters.Parameters.Curve.Order.BitLength);
		Assert.That(ecdsa.VerifyDigest(signature, digest, publicKey), Is.True, "The signature did not verify its own digest");

		// Verify against each digest with one signed bit inverted
		for (var bit = 0; bit < signedBits; bit++)
			Assert.That(ecdsa.VerifyDigest(signature, WithBitFlipped(digest, bit), publicKey), Is.False, $"The signature verified the digest with bit {bit} inverted");
	}

	#endregion

	#region Rejected Signatures

	/// <summary>Checks that a signature stops verifying when any of its bits is inverted.</summary>
	[Test]
	public void VerifyDigest_AnySignatureBitFlipped_ReturnsFalse([Values] ECDSAKeyType keyType) {
		// Sign a digest
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var publicKey = ecdsa.DerivePublicKey(privateKey);
		var digest = random.NextBytes(ecdsa.MessageDigestLength);
		var signature = ecdsa.SignDigest(privateKey, digest);
		Assert.That(ecdsa.VerifyDigest(signature, digest, publicKey), Is.True, "The unaltered signature did not verify");

		// Verify each copy of the signature with one bit inverted
		for (var bit = 0; bit < signature.Length * 8; bit++)
			Assert.That(ecdsa.VerifyDigest(WithBitFlipped(signature, bit), digest, publicKey), Is.False, $"The signature verified with bit {bit} inverted");
	}

	/// <summary>Checks that a truncated signature, or one with a trailing byte, does not verify.</summary>
	[Test]
	public void VerifyDigest_ResizedSignature_ReturnsFalse([Values] ECDSAKeyType keyType) {
		// Sign a digest
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var publicKey = ecdsa.DerivePublicKey(privateKey);
		var digest = random.NextBytes(ecdsa.MessageDigestLength);
		var signature = ecdsa.SignDigest(privateKey, digest);
		Assert.That(ecdsa.VerifyDigest(signature, digest, publicKey), Is.True, "The unaltered signature did not verify");

		// Verify every proper prefix of the signature, the empty one included
		for (var length = 0; length < signature.Length; length++)
			Assert.That(ecdsa.VerifyDigest(signature.AsSpan(0, length), digest, publicKey), Is.False, $"The signature verified when cut to {length} bytes");

		// Verify the signature with a trailing zero byte
		Assert.That(ecdsa.VerifyDigest(Tools.Array.Concat<byte>(signature, 0), digest, publicKey), Is.False, "The signature verified with a trailing byte");
	}

	/// <summary>Checks that a signature does not verify once any of its lengths takes a longer form, which BER reads as the same signature.</summary>
	[Test]
	public void VerifyDigest_LongerLengthForm_ReturnsFalse([Values] ECDSAKeyType keyType) {
		// Sign a digest and take the R and S integers of the signature
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var publicKey = ecdsa.DerivePublicKey(privateKey);
		var digest = random.NextBytes(ecdsa.MessageDigestLength);
		var signature = ecdsa.SignDigest(privateKey, digest);
		var rs = DerSig_To_R_And_S(signature);
		Assert.That(ecdsa.VerifyDigest(signature, digest, publicKey), Is.True, "The unaltered signature did not verify");
		Assert.That(EncodeSignature(rs, 0, 0, 0), Is.EqualTo(signature), "The shortest length forms did not reproduce the signature");

		// Encode the same integers with every combination of length forms, from the shortest form to four length octets
		for (var sequenceOctets = 0; sequenceOctets <= 4; sequenceOctets++) {
			for (var rOctets = 0; rOctets <= 4; rOctets++) {
				for (var sOctets = 0; sOctets <= 4; sOctets++) {
					// Skip the combination that is the signature itself, whose shortest sequence length may already take one length octet
					var encoding = EncodeSignature(rs, sequenceOctets, rOctets, sOctets);
					if (encoding.SequenceEqual(signature))
						continue;

					// The encoding carries the same integers, is not strict DER and does not verify
					var forms = $"length octets {sequenceOctets}, {rOctets} and {sOctets}";
					Assert.That(DerSig_To_R_And_S(encoding), Is.EqualTo(rs), $"The encoding with {forms} does not carry the same integers");
					Assert.That(CustomDsaEncoding.IsValidSignatureEncoding(encoding), Is.False, $"The encoding with {forms} passed as strict DER");
					Assert.That(ecdsa.VerifyDigest(encoding, digest, publicKey), Is.False, $"The signature verified with {forms}");
				}
			}
		}
	}

	/// <summary>Checks that the strict DER check returns false, and does not throw, for every proper prefix of a signature.</summary>
	[Test]
	public void IsValidSignatureEncoding_TruncatedSignature_ReturnsFalse([Values] ECDSAKeyType keyType) {
		// Sign a digest
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var signature = ecdsa.SignDigest(privateKey, random.NextBytes(ecdsa.MessageDigestLength));
		Assert.That(CustomDsaEncoding.IsValidSignatureEncoding(signature), Is.True, "The unaltered signature is not strict DER");

		// Check every proper prefix of the signature, the empty one included
		for (var length = 0; length < signature.Length; length++)
			Assert.That(CustomDsaEncoding.IsValidSignatureEncoding(signature[..length]), Is.False, $"The signature cut to {length} bytes passed as strict DER");
	}

	/// <summary>Checks that the strict DER check refuses an integer whose length octet is 128 or above, which DER does not read as a length.</summary>
	[Test]
	public void IsValidSignatureEncoding_IntegerLengthOctetFrom128_ReturnsFalse([Values(0x80, 0x81, 0xF0)] int lengthOctet) {
		// Build a one-byte integer and the longest integer whose length takes one octet, which pass in either order
		var shortInteger = new byte[] { 0x02, 0x01, 0x01 };
		var longestInteger = new byte[] { 0x02, 0x7F }.Concat(Enumerable.Repeat((byte)0x01, 0x7F)).ToArray();
		Assert.That(CustomDsaEncoding.IsValidSignatureEncoding(EncodeElement(0x30, longestInteger.Concat(shortInteger).ToArray(), 0)), Is.True,
			"A 127-byte R integer did not pass");
		Assert.That(CustomDsaEncoding.IsValidSignatureEncoding(EncodeElement(0x30, shortInteger.Concat(longestInteger).ToArray(), 0)), Is.True,
			"A 127-byte S integer did not pass");

		// Give an integer the length octet and as many content bytes, then check it as the R and as the S integer
		var integer = new byte[] { 0x02, (byte)lengthOctet }.Concat(Enumerable.Repeat((byte)0x01, lengthOctet)).ToArray();
		Assert.That(CustomDsaEncoding.IsValidSignatureEncoding(EncodeElement(0x30, integer.Concat(shortInteger).ToArray(), 0)), Is.False,
			$"An R integer with the length octet {lengthOctet} passed as strict DER");
		Assert.That(CustomDsaEncoding.IsValidSignatureEncoding(EncodeElement(0x30, shortInteger.Concat(integer).ToArray(), 0)), Is.False,
			$"An S integer with the length octet {lengthOctet} passed as strict DER");
	}

	/// <summary>Checks that the strict DER check passes a signature with one byte replaced only when it is the one DER encoding of its integers.</summary>
	[Test]
	public void IsValidSignatureEncoding_AnyByteReplaced_PassesOnlyCanonicalDer([Values] ECDSAKeyType keyType) {
		// Sign a digest
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var signature = ecdsa.SignDigest(privateKey, random.NextBytes(ecdsa.MessageDigestLength));

		// Replace each byte with every other value and re-encode the integers of each encoding that passes
		var passed = 0;
		for (var index = 0; index < signature.Length; index++) {
			for (var value = 0; value <= byte.MaxValue; value++) {
				var encoding = (byte[])signature.Clone();
				encoding[index] = (byte)value;
				if (!CustomDsaEncoding.IsValidSignatureEncoding(encoding))
					continue;
				passed++;
				Assert.That(R_And_S_To_DerSig(DerSig_To_R_And_S(encoding)), Is.EqualTo(encoding), $"Byte {index} set to {value} passed without being canonical DER");
			}
		}

		// The unaltered signature passes once for each of its bytes, and so do other values of its integer bytes
		Assert.That(passed, Is.GreaterThan(signature.Length), "No altered signature passed, so the check compared nothing");
	}

	/// <summary>Checks that a signature does not verify under the public key of another key.</summary>
	[Test]
	public void VerifyDigest_OtherPublicKey_ReturnsFalse([Values] ECDSAKeyType keyType) {
		// Sign a digest under one key
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var digest = random.NextBytes(ecdsa.MessageDigestLength);
		var signature = ecdsa.SignDigest(privateKey, digest);
		Assert.That(ecdsa.VerifyDigest(signature, digest, ecdsa.DerivePublicKey(privateKey)), Is.True, "The signature did not verify under its own key");

		// Verify it under the public key of another key
		var otherPublicKey = ecdsa.DerivePublicKey(ecdsa.GeneratePrivateKey(random.NextBytes(32)));
		Assert.That(ecdsa.VerifyDigest(signature, digest, otherPublicKey), Is.False, "The signature verified under another key");
	}

	/// <summary>Checks that verification returns false, and does not throw, when the public key bytes do not parse.</summary>
	[Test]
	public void VerifyDigest_UnparsablePublicKey_ReturnsFalse([Values] ECDSAKeyType keyType) {
		// Sign a digest and take the compressed public key bytes
		var ecdsa = new ECDSA(keyType);
		var random = new Random(31337);
		var privateKey = ecdsa.GeneratePrivateKey(random.NextBytes(32));
		var digest = random.NextBytes(ecdsa.MessageDigestLength);
		var signature = ecdsa.SignDigest(privateKey, digest);
		var publicKey = ecdsa.DerivePublicKey(privateKey).RawBytes;
		Assert.That(ecdsa.VerifyDigest(signature, digest, publicKey), Is.True, "The signature did not verify under its own public key bytes");

		// Verify under empty, truncated and extended key bytes, and under the key with an uncompressed-point prefix
		var uncompressedPrefix = (byte[])publicKey.Clone();
		uncompressedPrefix[0] = 0x04;
		Assert.That(ecdsa.VerifyDigest(signature, digest, ReadOnlySpan<byte>.Empty), Is.False, "The signature verified under an empty public key");
		Assert.That(ecdsa.VerifyDigest(signature, digest, publicKey.AsSpan(0, publicKey.Length - 1)), Is.False, "The signature verified under a truncated public key");
		Assert.That(ecdsa.VerifyDigest(signature, digest, Tools.Array.Concat<byte>(publicKey, 0)), Is.False, "The signature verified under an extended public key");
		Assert.That(ecdsa.VerifyDigest(signature, digest, uncompressedPrefix), Is.False, "The signature verified under a key with an uncompressed-point prefix");
	}

	#endregion

	#region Configurations

	/// <summary>Checks that the fixed-curve class and the registered scheme of a curve derive keys and sign messages as the generic scheme of that curve.</summary>
	[Test]
	[TestCaseSource(nameof(FixedCurveSchemes))]
	public void FixedCurveAndRegisteredSchemes_SignAsTheirCurve(ECDSAKeyType keyType, ECDSA fixedCurveScheme, DSS dss) {
		// Create the generic and registered schemes of the curve
		var ecdsa = new ECDSA(keyType);
		var registeredScheme = Signers.Create(dss);
		var random = new Random(31337);

		// Derive a key from each seed and sign a message of growing length with every scheme
		for (var iteration = 0; iteration < SigningIterations; iteration++) {
			var seed = random.NextBytes(32);
			var message = random.NextBytes(iteration * 16);
			var privateKey = ecdsa.GeneratePrivateKey(seed);
			var signature = ecdsa.Sign(privateKey, message);
			Assert.That(fixedCurveScheme.Sign(fixedCurveScheme.GeneratePrivateKey(seed), message), Is.EqualTo(signature),
				$"The fixed-curve class signed message {iteration} differently");
			Assert.That(registeredScheme.Sign(registeredScheme.CreatePrivateKey(seed), message, 0), Is.EqualTo(signature),
				$"The registered scheme signed message {iteration} differently");
			Assert.That(registeredScheme.Verify(signature, message, ecdsa.DerivePublicKey(privateKey)), Is.True,
				$"The registered scheme did not verify signature {iteration}");
		}
	}

	#endregion

	private static string RandomString(int length) {
		var rng = new Random(31337);
		const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
		return new string(Enumerable.Repeat(chars, length)
			.Select(s => s[rng.Next(s.Length)]).ToArray());
	}

	private static bool IsLowS(BigInteger order, BigInteger s) => s.CompareTo(order.ShiftRight(1)) <= 0;

	private static BigInteger[] DerSig_To_R_And_S(byte[] derSig) {
		if (derSig == null) {
			throw new ArgumentNullException(nameof(derSig));
		}

		try {
			var decoder = new Asn1InputStream(derSig);
			var derSequence = decoder.ReadObject() as DerSequence;
			if (derSequence is not { Count: 2 }) {
				throw new FormatException(InvalidDerSignature);
			}

			var r = (derSequence[0] as DerInteger)?.Value;
			var s = (derSequence[1] as DerInteger)?.Value;
			return new[] { r, s };
		} catch (Exception ex) {
			throw new FormatException(InvalidDerSignature, ex);
		}
	}

	private static byte[] R_And_S_To_DerSig(BigInteger[] rs) {
		if (rs == null)
			throw new ArgumentNullException(nameof(rs));
		if (rs.Length != 2) {
			throw new ArgumentException(InvalidRAndSSignature, nameof(rs));
		}

		using (var outputStream = new MemoryStream()) {
			using (var sequenceGenerator = new DerSequenceGenerator(outputStream)) {
				sequenceGenerator.AddObject(new DerInteger(rs[0]));
				sequenceGenerator.AddObject(new DerInteger(rs[1]));
			}
			return outputStream.ToArray();
		}
	}

	/// <summary>
	/// Encodes a signature's integers as a sequence, giving each length octet count to the sequence, the R integer and the S integer.
	/// A count of zero writes the shortest length form, and a higher count writes the long form with that many length octets.
	/// </summary>
	private static byte[] EncodeSignature(BigInteger[] rs, int sequenceLengthOctets, int rLengthOctets, int sLengthOctets) {
		// Encode the integers, then the sequence that holds them
		var r = EncodeElement(0x02, rs[0].ToByteArray(), rLengthOctets);
		var s = EncodeElement(0x02, rs[1].ToByteArray(), sLengthOctets);
		return EncodeElement(0x30, r.Concat(s).ToArray(), sequenceLengthOctets);
	}

	/// <summary>
	/// Encodes an element of under 256 content bytes. A length octet count of zero writes the shortest length form, and a higher count
	/// writes the long form with that many length octets, zero-padded.
	/// </summary>
	private static byte[] EncodeElement(byte tag, byte[] content, int lengthOctets) {
		// Write the length in the shortest form, or in the long form zero-padded to the given number of octets
		byte[] length;
		if (lengthOctets == 0)
			length = content.Length < 0x80 ? new[] { (byte)content.Length } : new byte[] { 0x81, (byte)content.Length };
		else
			length = new[] { (byte)(0x80 | lengthOctets) }.Concat(new byte[lengthOctets - 1]).Append((byte)content.Length).ToArray();

		// Join the tag, the length and the content
		return new[] { tag }.Concat(length).Concat(content).ToArray();
	}

	/// <summary>Supplies each fixed-curve ECDSA class with its curve and its registered scheme.</summary>
	private static IEnumerable<TestCaseData> FixedCurveSchemes() {
		yield return new TestCaseData(ECDSAKeyType.SECP256K1, new SECP256k1(), DSS.ECDSA_SECP256k1);
		yield return new TestCaseData(ECDSAKeyType.SECP384R1, new SECP384R1(), DSS.ECDSA_SECP384R1);
		yield return new TestCaseData(ECDSAKeyType.SECP521R1, new SECP521R1(), DSS.ECDSA_SECP521R1);
		yield return new TestCaseData(ECDSAKeyType.SECT283K1, new SECT283K1(), DSS.ECDSA_SECT283K1);
	}

	/// <summary>Returns a copy of the bytes with one bit inverted, counting bits from the most significant bit of the first byte.</summary>
	private static byte[] WithBitFlipped(byte[] bytes, long bitIndex) {
		// Copy the bytes and invert the bit
		var flipped = (byte[])bytes.Clone();
		Bits.SetBit(flipped, bitIndex, !Bits.ReadBit(flipped, bitIndex));
		return flipped;
	}

	#region Key Derivation Determinism

	[Test]
	[TestCase(ECDSAKeyType.SECP256K1)]
	[TestCase(ECDSAKeyType.SECP384R1)]
	[TestCase(ECDSAKeyType.SECP521R1)]
	[TestCase(ECDSAKeyType.SECT283K1)]
	public void GeneratePrivateKey_SameSeed_ProducesSameKey(ECDSAKeyType keyType) {
		var ecdsa1 = new ECDSA(keyType);
		var seed = Tools.Crypto.GenerateCryptographicallyRandomBytes(32);
		var sk1 = ecdsa1.GeneratePrivateKey(seed);
		// Create a fresh ECDSA instance to ensure no shared RNG state
		var ecdsa2 = new ECDSA(keyType);
		var sk2 = ecdsa2.GeneratePrivateKey(seed);
		Assert.That(sk2.RawBytes, Is.EqualTo(sk1.RawBytes),
			"Same seed must produce identical private keys across instances");
	}

	[Test]
	[TestCase(ECDSAKeyType.SECP256K1)]
	[TestCase(ECDSAKeyType.SECP384R1)]
	[TestCase(ECDSAKeyType.SECP521R1)]
	[TestCase(ECDSAKeyType.SECT283K1)]
	public void GeneratePrivateKey_DifferentSeeds_ProduceDifferentKeys(ECDSAKeyType keyType) {
		var ecdsa = new ECDSA(keyType);
		var sk1 = ecdsa.GeneratePrivateKey(Tools.Crypto.GenerateCryptographicallyRandomBytes(32));
		var sk2 = ecdsa.GeneratePrivateKey(Tools.Crypto.GenerateCryptographicallyRandomBytes(32));
		Assert.That(sk1.RawBytes.SequenceEqual(sk2.RawBytes), Is.False,
			"Different seeds must produce different private keys");
	}

	#endregion
}

