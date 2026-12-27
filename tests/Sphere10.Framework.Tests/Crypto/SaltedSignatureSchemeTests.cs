// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Tests of <see cref="SaltedSignatureScheme{TPrivateKey, TPublicKey, TScheme}"/> over WAMS, which signs the inner scheme's digest of a
/// fresh salt followed by the message and appends the salt to the signature.
/// </summary>
[TestFixture]
public class SaltedSignatureSchemeTests {

	/// <summary>The length in bytes of the salts that the tests draw, that of the inner scheme's Blake2b-128 hash.</summary>
	private const int SaltSize = 16;

	private static readonly byte[] Secret = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();

	private static readonly byte[] Message = Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog");

	/// <summary>Checks that a salted scheme takes the message itself as its message digest, of no fixed length.</summary>
	[Test]
	public void CalculateMessageDigest_AnyMessage_GivesTheMessageItself() {
		// Take the digest of a message, which signing salts later
		var (salted, _) = CreateScheme();
		Assert.That(salted.CalculateMessageDigest(Message), Is.EqualTo(Message), "The message digest");
		Assert.That(salted.MessageDigestLength, Is.Zero, "The message digest length");
	}

	/// <summary>
	/// Checks that a signature of a message verifies that message, and neither another message nor the message cut short or extended by one
	/// byte, under several one-time keys.
	/// </summary>
	[Test]
	public void Sign_AnyMessage_VerifiesThatMessageOnly() {
		// Sign the message with each one-time key of a batch
		var (salted, inner) = CreateScheme();
		var privateKey = inner.GeneratePrivateKey(Secret);
		var publicKey = inner.DerivePublicKeyForBatch(privateKey, 0);
		for (var nonce = 0UL; nonce < 4; nonce++) {
			var signature = salted.Sign(privateKey, Message, nonce);
			Assert.That(salted.Verify(signature, Message, publicKey), Is.True, $"Signature {nonce} did not verify its message");

			// Another message, and the message cut short or extended, do not verify
			Assert.That(salted.Verify(signature, Encoding.ASCII.GetBytes("Another message"), publicKey), Is.False, $"Signature {nonce} verified another message");
			Assert.That(salted.Verify(signature, Message[..^1], publicKey), Is.False, $"Signature {nonce} verified the message cut short");
			Assert.That(salted.Verify(signature, Message.Append((byte)0).ToArray(), publicKey), Is.False, $"Signature {nonce} verified the message extended");
		}
	}

	/// <summary>
	/// Checks that a salted signature is the inner scheme's signature of its own digest of the salt followed by the message, with the salt
	/// appended, so that the salt precedes the message in the hash.
	/// </summary>
	[Test]
	public void SignDigest_AnyMessage_SignsTheInnerDigestOfSaltAndMessage() {
		// Sign the message, then split off the salt
		var (salted, inner) = CreateScheme();
		var privateKey = inner.GeneratePrivateKey(Secret);
		var signature = salted.SignDigest(privateKey, Message, 1);
		var innerSignature = signature[..^SaltSize];
		var salt = signature[^SaltSize..];

		// The inner scheme signs its digest of the salt followed by the message alike
		var innerDigest = inner.CalculateMessageDigest(Tools.Array.Concat<byte>(salt, Message));
		Assert.That(innerSignature, Is.EqualTo(inner.SignDigest(privateKey, innerDigest, 1)), "The inner signature is not that of the salted digest");
		Assert.That(inner.VerifyDigest(innerSignature, innerDigest, inner.DerivePublicKey(privateKey, 1).RawBytes), Is.True, "The inner signature did not verify");
	}

	/// <summary>Checks that each signature draws its own salt, so that two signatures of one message under two one-time keys differ and both verify.</summary>
	[Test]
	public void Sign_OneMessageTwice_DrawsTwoSalts() {
		// Sign one message under two one-time keys
		var (salted, inner) = CreateScheme();
		var privateKey = inner.GeneratePrivateKey(Secret);
		var publicKey = inner.DerivePublicKeyForBatch(privateKey, 0);
		var first = salted.Sign(privateKey, Message, 0);
		var second = salted.Sign(privateKey, Message, 1);

		// The salts differ, and each signature verifies
		Assert.That(second[^SaltSize..], Is.Not.EqualTo(first[^SaltSize..]), "The signatures share a salt");
		Assert.That(salted.Verify(first, Message, publicKey), Is.True, "The first signature did not verify");
		Assert.That(salted.Verify(second, Message, publicKey), Is.True, "The second signature did not verify");
	}

	/// <summary>Checks that a signature stops verifying when any byte of its salt is altered.</summary>
	[Test]
	public void Verify_AnySaltByteAltered_ReturnsFalse() {
		// Sign the message
		var (salted, inner) = CreateScheme();
		var privateKey = inner.GeneratePrivateKey(Secret);
		var publicKey = inner.DerivePublicKeyForBatch(privateKey, 0);
		var signature = salted.Sign(privateKey, Message, 2);
		Assert.That(salted.Verify(signature, Message, publicKey), Is.True, "The unaltered signature did not verify");

		// Alter each byte of the salt in turn
		for (var index = signature.Length - SaltSize; index < signature.Length; index++) {
			var altered = (byte[])signature.Clone();
			altered[index] ^= 1;
			Assert.That(salted.Verify(altered, Message, publicKey), Is.False, $"The signature verified with salt byte {index - signature.Length + SaltSize} altered");
		}
	}

	/// <summary>Creates a salted scheme over WAMS of height 2 with Blake2b-128, and the inner scheme.</summary>
	private static (SaltedSignatureScheme<AMS.PrivateKey, AMS.PublicKey, WAMS> Salted, WAMS Inner) CreateScheme() {
		// Salt with as many bytes as the inner scheme's hash gives
		var inner = new WAMS(2, 4, CHF.Blake2b_128);
		return (new SaltedSignatureScheme<AMS.PrivateKey, AMS.PublicKey, WAMS>(CHF.Blake2b_128, SaltSize, inner), inner);
	}

}
