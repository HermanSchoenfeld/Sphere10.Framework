// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Regression tests for the birthday attack on salted signatures. Version 1.1 of the W-OTS# paper, and the Framework up to 3.2.8, signed a
/// salted hash of the message digest <c>H(m)</c>, so two messages whose digests collide shared every signature whatever the salt. The
/// attacker finds such a pair offline, asks for a signature of the agreed message and presents it for the malicious one. The hash is cut to
/// 24 and 32 bits here, so that a collision takes a few thousand hashes, and is registered under two CHF values that the core library leaves
/// unregistered and no other core test uses.
/// </summary>
[TestFixture]
public class SaltedDigestBirthdayAttackTests {

	/// <summary>Blake2b cut to 24 bits, for W-OTS#, registered in place of a hash that the core library does not provide.</summary>
	private const CHF ShortHash24 = CHF.Tiger2_5_128;

	/// <summary>Blake2b cut to 32 bits, for WAMS#, whose key codes need hashes of at least 4 bytes.</summary>
	private const CHF ShortHash32 = CHF.Tiger2_5_160;

	/// <summary>The number of keys that sign each agreed message, each with a salt of its own.</summary>
	private const int SigningKeys = 8;

	/// <summary>Registers Blake2b cut to 3 and 4 bytes under the two CHF values that the tests use.</summary>
	[OneTimeSetUp]
	public void RegisterShortHashes() {
		// Register the cut hashes, whose collisions take about 2^12 and 2^16 hashes
		Hashers.Register(ShortHash24, () => new Blake2b(new Blake2b.Config(3)));
		Hashers.Register(ShortHash32, () => new Blake2b(new Blake2b.Config(4)));
	}

	/// <summary>
	/// Checks that a W-OTS# signature of an agreed message does not verify a malicious message whose hash collides with it, under the salt
	/// of any of several keys.
	/// </summary>
	[Test]
	public void Sign_MessageWhoseHashCollides_SignatureDoesNotVerifyIt([Values(1, 4, 8)] int w, [Values] bool optimized) {
		// Find two messages whose hashes collide, as the attacker does before asking for a signature
		var (agreed, malicious) = FindCollision(ShortHash24);
		Assert.That(Hashers.Hash(ShortHash24, malicious), Is.EqualTo(Hashers.Hash(ShortHash24, agreed)), "The hashes do not collide");
		Assert.That(malicious, Is.Not.EqualTo(agreed), "The messages are the same");

		// Sign the agreed message under several keys, each signature verifying it and none verifying the malicious message
		var wots = new WOTSSharp(w, ShortHash24, optimized);
		for (var keyNo = 0; keyNo < SigningKeys; keyNo++) {
			var keys = wots.GenerateKeys(Encoding.ASCII.GetBytes($"Signing key {keyNo}"));
			var signature = wots.Sign(keys.PrivateKey, agreed);
			Assert.That(wots.Verify(signature, keys.PublicKey, agreed), Is.True, $"Key {keyNo} did not verify the agreed message");
			Assert.That(wots.Verify(signature, keys.PublicKey, malicious), Is.False, $"Key {keyNo} signed the malicious message along with the agreed one");
		}
	}

	/// <summary>
	/// Checks that a WAMS# signature of an agreed message does not verify a malicious message whose hash collides with it, with any one-time
	/// key of a batch.
	/// </summary>
	[Test]
	public void Sign_MessageWhoseHashCollides_WamsSharpSignatureDoesNotVerifyIt([Values(0, 2)] int h) {
		// Find two messages whose hashes collide
		var (agreed, malicious) = FindCollision(ShortHash32);
		Assert.That(Hashers.Hash(ShortHash32, malicious), Is.EqualTo(Hashers.Hash(ShortHash32, agreed)), "The hashes do not collide");

		// Sign the agreed message with every one-time key of a batch, no signature verifying the malicious message
		var wams = new WAMSSharp(h, 4, ShortHash32);
		var privateKey = wams.GeneratePrivateKey(Encoding.ASCII.GetBytes("A secret of thirty-two bytes...."));
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 0);
		for (var index = 0; index < 1 << h; index++) {
			var signature = wams.Sign(privateKey, agreed, 0, index);
			Assert.That(wams.Verify(signature, agreed, publicKey), Is.True, $"One-time key {index} did not verify the agreed message");
			Assert.That(wams.Verify(signature, malicious, publicKey), Is.False, $"One-time key {index} signed the malicious message along with the agreed one");
		}
	}

	/// <summary>
	/// Checks that a salted signature over a scheme whose message digest is short does not verify a malicious message whose digest collides
	/// with that of the agreed message, over several signatures with salts of their own.
	/// </summary>
	[Test]
	public void Sign_MessageWhoseDigestCollides_SaltedSchemeSignatureDoesNotVerifyIt() {
		// Find two messages whose digests under the inner scheme collide
		var (agreed, malicious) = FindCollision(ShortHash32);
		var inner = new WAMS(2, 4, ShortHash32);
		Assert.That(inner.CalculateMessageDigest(malicious), Is.EqualTo(inner.CalculateMessageDigest(agreed)), "The digests do not collide");

		// Sign the agreed message with each one-time key of a batch, no signature verifying the malicious message
		var salted = new SaltedSignatureScheme<AMS.PrivateKey, AMS.PublicKey, WAMS>(ShortHash32, 4, inner);
		var privateKey = inner.GeneratePrivateKey(Encoding.ASCII.GetBytes("A secret of thirty-two bytes...."));
		var publicKey = inner.DerivePublicKeyForBatch(privateKey, 0);
		for (var nonce = 0UL; nonce < 4; nonce++) {
			var signature = salted.Sign(privateKey, agreed, nonce);
			Assert.That(salted.Verify(signature, agreed, publicKey), Is.True, $"Signature {nonce} did not verify the agreed message");
			Assert.That(salted.Verify(signature, malicious, publicKey), Is.False, $"Signature {nonce} signed the malicious message along with the agreed one");
		}
	}

	/// <summary>
	/// Finds an agreed and a malicious message whose hashes collide, the way the birthday attack does: variants of each message go into a
	/// table by their hash until a variant of one hashes to a variant of the other. The variants differ only in a reference number.
	/// </summary>
	private static (byte[] Agreed, byte[] Malicious) FindCollision(CHF chf) {
		// Hash a variant of each message in turn until one meets a variant of the other
		var agreedByHash = new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance);
		var maliciousByHash = new Dictionary<byte[], byte[]>(ByteArrayEqualityComparer.Instance);
		for (var variant = 0L; ; variant++) {
			// The next agreed variant ends the search when a malicious variant already has its hash
			var agreed = Encoding.ASCII.GetBytes($"I, Alice, agree to pay Bob $10 for the bicycle. Ref {variant:x10}.");
			var agreedHash = Hashers.Hash(chf, agreed);
			if (maliciousByHash.TryGetValue(agreedHash, out var maliciousMatch))
				return (agreed, maliciousMatch);
			agreedByHash[agreedHash] = agreed;

			// The next malicious variant ends it when an agreed variant already has its hash
			var malicious = Encoding.ASCII.GetBytes($"I, Alice, agree to pay Mallory $10,000 for nothing. Ref {variant:x10}.");
			var maliciousHash = Hashers.Hash(chf, malicious);
			if (agreedByHash.TryGetValue(maliciousHash, out var agreedMatch))
				return (agreedMatch, malicious);
			maliciousByHash[maliciousHash] = malicious;
		}
	}

}
