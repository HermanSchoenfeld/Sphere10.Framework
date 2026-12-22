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
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
namespace Sphere10.Framework.Tests;

[TestFixture]
public class WAMSTests {
	/// <summary>The longest that a verification of a damaged signature may take before its test fails.</summary>
	private static readonly TimeSpan VerificationTimeLimit = TimeSpan.FromSeconds(30);

	private static readonly byte[] Secret = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 };

	private AMS BuildWAMS(AMSOTS ots, CHF chf, int w, int h) {
		switch (ots) {
			case AMSOTS.WOTS:
				return new WAMS(h, w, chf);
			case AMSOTS.WOTS_Sharp:
				return new WAMSSharp(h, w, chf);
			default:
				throw new NotSupportedException(ots.ToString());
		}
	}

	[Test]
	public void Signature_Consistency(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)]
		AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Values(1, 3, 8)] int w,
		[Values(0, 4, 8)] byte h,
		[Values(0, 1, 100, 23482, 21, 77, 28322)]
		int batch) {
		var wams = BuildWAMS(ots, algorithm, w, h);
		var key = wams.GeneratePrivateKey(Secret);
		var sig = wams.Sign(key, Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog"), (ulong)batch, 0);
		var sig2 = wams.Sign(key, Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog"), (ulong)batch, 0);
		if (ots == AMSOTS.WOTS)
			Assert.That(sig2, Is.EqualTo(sig));
		else
			Assert.That(sig2, Is.Not.EqualTo(sig));
	}

	[Test]
	public void SignVerify_Basic(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)]
		AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Values(1, 3, 8)] int w,
		[Values(0, 4, 8)] byte h,
		[Values(0, 1, 100, 23482, 21, 77, 28322)]
		int batch) {
		var wams = BuildWAMS(ots, algorithm, w, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, (ulong)batch, true);

		var message = Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog");
		var sig = wams.Sign(privateKey, message, publicKey.BatchNo, 0);
		Assert.That(wams.Verify(sig, message, publicKey), Is.True);
	}

	[Test]
	public void SignVerify_AllOTSKeys(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)]
		AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Values(1, 3, 8)] int w,
		[Values(0, 4, 8)] byte h,
		[Values(0, 1, 100, 23482, 21, 77, 28322)]
		int batch) {

		var wams = BuildWAMS(ots, algorithm, w, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, (ulong)batch, true);
		var messageDigest = Hashers.Hash(algorithm, Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog"));

		for (var i = 0; i < 1 << privateKey.Height; i++) {
			var sig = wams.SignDigest(privateKey, messageDigest, (ulong)batch, i);
			Assert.That(wams.VerifyDigest(sig, messageDigest, publicKey.RawBytes), Is.True);
		}
	}

	[Test]
	public void SigVerify_AllHeights(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)]
		AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Values(1, 3, 8)] int w,
		[Values(0, 4, 8)] byte h) {
		var wams = BuildWAMS(ots, algorithm, w, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 0, true);

		var message = Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog");
		var sig = wams.Sign(privateKey, message, publicKey.BatchNo, 0);
		Assert.That(wams.Verify(sig, message, publicKey), Is.True);
	}

	[Test]
	public void KeyTest_Basic_True(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)]
		AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Values(1, 3, 8)] int w,
		[Values(0, 4, 8)] byte h,
		[Values(0, 1, 100, 23482, 21, 77, 28322)]
		int batch) {
		var wams = BuildWAMS(ots, algorithm, w, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, (ulong)batch);
		var bytes = publicKey.RawBytes.ToArray();
		Assert.That(wams.IsPublicKey(privateKey, bytes), Is.True);
	}

	[Test]
	public void KeyTest_Basic_False(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)]
		AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)]
		CHF algorithm,
		[Values(1, 3, 8)] int w,
		[Values(0, 4, 8)] byte h,
		[Values(0, 1, 100, 23482, 21, 77, 28322)]
		int batch) {
		var wams = BuildWAMS(ots, algorithm, w, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, (ulong)batch);
		var bytes = publicKey.RawBytes.ToArray();
		unchecked {
			bytes[0] += 1;
		}
		Assert.That(wams.IsPublicKey(privateKey, bytes), Is.False);
	}

	#region Keys

	/// <summary>
	/// Checks that a private key holds the version, the one-time scheme, the height of its scheme, the Winternitz parameter and the secret
	/// at their offsets, and that it reports that height.
	/// </summary>
	[Test]
	public void GeneratePrivateKey_AnyHeight_HoldsAndReportsTheSchemeHeight(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w,
		[Values(0, 1, 2, 3, 8, 16, 20)] int h) {
		// Lay out the expected key bytes
		var expected = new byte[64];
		expected[0] = AMS.Version;
		expected[1] = (byte)ots;
		expected[3] = (byte)h;
		expected[4] = (byte)w;
		Secret.CopyTo(expected, 32);

		// Generate the key, which derives no batch and so costs the same at every height
		var wams = BuildWAMS(ots, algorithm, w, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		Assert.That(privateKey.RawBytes, Is.EqualTo(expected));
		Assert.That(privateKey.Version, Is.EqualTo(AMS.Version));
		Assert.That(privateKey.Height, Is.EqualTo(h), "The key reports another height than its scheme");
	}

	/// <summary>
	/// Checks that a batch holds two to the power of the height one-time keys. The batch root in the public key has to be the Merkle root
	/// of that many one-time public key hashes, each generated here from its own seed of key index, batch number and private key.
	/// </summary>
	[Test]
	public void DerivePublicKeyForBatch_AnyHeight_CommitsToEveryOneTimeKeyOfTheBatch(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(0, 1, 2, 5)] int h,
		[Values(0, 77)] int batch) {
		// Derive the public key of the batch
		var wams = BuildWAMS(ots, algorithm, 4, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, (ulong)batch);

		// Generate the one-time keys of the batch without the scheme and hash them into a Merkle root
		var oneTimeScheme = ots == AMSOTS.WOTS ? new WOTS(4, algorithm, true) : new WOTSSharp(4, algorithm, true);
		var oneTimeKeys = new SimpleMerkleTree(algorithm);
		for (var index = 0; index < 1 << h; index++) {
			var seed = Tools.Array.Concat<byte>(EndianBitConverter.Little.GetBytes((uint)index), EndianBitConverter.Little.GetBytes((ulong)batch), privateKey.RawBytes);
			oneTimeKeys.Leafs.Add(oneTimeScheme.GenerateKeys(seed).PublicKeyHash.Value);
		}

		// The public key is the key code, the batch number, the spam code and that root
		Assert.That(publicKey.BatchRoot, Is.EqualTo(oneTimeKeys.Root), $"The batch root does not commit to {1 << h} one-time keys");
		Assert.That(publicKey.BatchNo, Is.EqualTo((ulong)batch));
		Assert.That(publicKey.KeyCode, Is.EqualTo(privateKey.KeyCode));
		Assert.That(publicKey.SpamCode, Is.EqualTo(EndianBitConverter.Little.ToUInt32(oneTimeKeys.Leafs[0], wams.MessageDigestLength - 4)));
		Assert.That(publicKey.RawBytes, Has.Length.EqualTo(16 + wams.MessageDigestLength));
	}

	/// <summary>
	/// Checks that every one-time key of a batch signs, each as a different key, and that a signature carries the height, the key index and
	/// an authentication path of as many hashes as the height.
	/// </summary>
	[Test]
	public void SignDigest_EveryKeyOfBatch_SignsWithPathOfTheHeight(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(0, 1, 2, 5)] int h) {
		// Derive the public key of a batch
		var wams = BuildWAMS(ots, algorithm, 4, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 9, true).RawBytes;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		var lengthBeforePath = 3 + wams.Config.OTS.PublicKeySize.Length * wams.Config.OTS.PublicKeySize.Width
			+ wams.Config.OTS.SignatureSize.Length * wams.Config.OTS.SignatureSize.Width;

		// Sign with each one-time key of the batch
		var oneTimePublicKeys = new string[1 << h];
		for (var index = 0; index < 1 << h; index++) {
			var signature = wams.SignDigest(privateKey, digest, 9, index);
			Assert.That(signature[0], Is.EqualTo(h), $"Signature {index} carries another height");
			Assert.That(EndianBitConverter.Little.ToUInt16(signature, 1), Is.EqualTo(index), $"Signature {index} carries another one-time key index");
			Assert.That(signature, Has.Length.EqualTo(lengthBeforePath + h * wams.MessageDigestLength), $"Signature {index} has a path of another length");
			Assert.That(wams.IsWellFormedSignature(signature), Is.True, $"Signature {index} is not well formed");
			Assert.That(wams.VerifyDigest(signature, digest, publicKey), Is.True, $"Signature {index} did not verify");
			oneTimePublicKeys[index] = signature.AsSpan(3, wams.MessageDigestLength).ToArray().ToHexString();
		}
		Assert.That(oneTimePublicKeys, Is.Unique, "Two indexes signed with the same one-time key");
	}

	/// <summary>Checks that a signer nonce selects the batch and the one-time key of a batch of two to the power of the height keys.</summary>
	[Test]
	public void SignDigest_NonceAtAnyHeight_SelectsBatchAndKeyOfTheHeight(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(0, 1, 3)] int h) {
		// Sign with the first and last nonce of the first batch, the first of the second and one inside the fourth
		var wams = BuildWAMS(ots, algorithm, 4, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var batchLength = 1UL << h;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		foreach (var nonce in new[] { 0UL, batchLength - 1, batchLength, 3 * batchLength + batchLength / 2 }) {
			var publicKey = wams.DerivePublicKey(privateKey, nonce);
			var signature = wams.SignDigest(privateKey, digest, nonce);
			Assert.That(publicKey.BatchNo, Is.EqualTo(nonce / batchLength), $"Nonce {nonce} derived the key of another batch");
			Assert.That(EndianBitConverter.Little.ToUInt16(signature, 1), Is.EqualTo(nonce % batchLength), $"Nonce {nonce} signed with another one-time key");
			Assert.That(wams.VerifyDigest(signature, digest, publicKey.RawBytes), Is.True, $"The signature of nonce {nonce} did not verify");
		}
	}

	/// <summary>Checks that the bytes of a private key parse into an equal key, which derives the same public key.</summary>
	[Test]
	public void TryParsePrivateKey_BytesOfAKey_GivesAnEqualKey(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(0, 2, 5, 20)] int h) {
		// Parse a copy of the bytes of a generated key
		var wams = BuildWAMS(ots, algorithm, 4, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		Assert.That(wams.TryParsePrivateKey((byte[])privateKey.RawBytes.Clone(), out var parsed), Is.True, "The bytes of a key were refused");
		Assert.That(parsed.RawBytes, Is.EqualTo(privateKey.RawBytes));
		Assert.That(parsed.Height, Is.EqualTo(h));
		Assert.That(parsed.KeyCode, Is.EqualTo(privateKey.KeyCode));
		Assert.That(parsed, Is.EqualTo(privateKey));

		// Derive a public key from each, where a batch is small enough to derive
		if (h <= 5)
			Assert.That(wams.DerivePublicKeyForBatch(parsed, 3), Is.EqualTo(wams.DerivePublicKeyForBatch(privateKey, 3)), "The parsed key derives another public key");
	}

	/// <summary>Checks that bytes shorter or longer than a private key are not one, and that parsing them does not throw.</summary>
	[Test]
	public void TryParsePrivateKey_BytesOfOtherLength_ReturnsFalse(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(0, 1, 2, 3, 4, 32, 63, 65, 128)] int length) {
		// Cut or extend the bytes of a generated key
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var bytes = new byte[length];
		privateKey.RawBytes.AsSpan(0, Math.Min(length, privateKey.RawBytes.Length)).CopyTo(bytes);
		Assert.That(wams.TryParsePrivateKey(bytes, out var parsed), Is.False, $"{length} bytes were read as a private key");
		Assert.That(parsed, Is.Null);
	}

	/// <summary>Checks that bytes with another version, or with a height beyond the maximum, are not a private key.</summary>
	[Test]
	public void TryParsePrivateKey_OtherVersionOrHeightBeyondMaximum_ReturnsFalse(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm) {
		// Change the version byte of a generated key
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		foreach (var version in new byte[] { 0, 2, 255 }) {
			var bytes = (byte[])privateKey.RawBytes.Clone();
			bytes[0] = version;
			Assert.That(wams.TryParsePrivateKey(bytes, out _), Is.False, $"Version {version} was read as a private key");
		}

		// Change the height byte, where the maximum height is still a key
		foreach (var height in new[] { AMS.MaxHeight, AMS.MaxHeight + 1, 255 }) {
			var bytes = (byte[])privateKey.RawBytes.Clone();
			bytes[3] = (byte)height;
			Assert.That(wams.TryParsePrivateKey(bytes, out var parsed), Is.EqualTo(height <= AMS.MaxHeight), $"Height {height} was read wrongly");
			if (height <= AMS.MaxHeight)
				Assert.That(parsed.Height, Is.EqualTo(height));
		}
	}

	/// <summary>Checks that keys with the same bytes are equal and share a hash code, and that keys with other bytes are not equal.</summary>
	[Test]
	public void Equals_KeysWithTheSameBytes_AreEqual(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm) {
		// Generate a private key twice from one secret and once from another
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var samePrivateKey = wams.GeneratePrivateKey(Secret);
		var otherPrivateKey = wams.GeneratePrivateKey(Enumerable.Reverse(Secret).ToArray());
		Assert.That(samePrivateKey, Is.EqualTo(privateKey));
		Assert.That(samePrivateKey.GetHashCode(), Is.EqualTo(privateKey.GetHashCode()));
		Assert.That(otherPrivateKey, Is.Not.EqualTo(privateKey));

		// Derive the public key of one batch twice, once with its batch remembered, and that of another batch
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 5);
		var samePublicKey = wams.DerivePublicKeyForBatch(samePrivateKey, 5, true);
		var otherPublicKey = wams.DerivePublicKeyForBatch(privateKey, 6);
		Assert.That(samePublicKey, Is.EqualTo(publicKey));
		Assert.That(samePublicKey.GetHashCode(), Is.EqualTo(publicKey.GetHashCode()));
		Assert.That(samePrivateKey.DerivedKeys[5], Is.EqualTo(publicKey), "The key remembered with its batch differs from the key");
		Assert.That(otherPublicKey, Is.Not.EqualTo(publicKey));
		Assert.That(publicKey.Equals(null), Is.False);

		// A set holds one of each
		Assert.That(new HashSet<AMS.Key> { privateKey, samePrivateKey, otherPrivateKey, publicKey, samePublicKey, otherPublicKey }, Has.Count.EqualTo(4));
	}

	#endregion

	#region Repeated Signing

	/// <summary>
	/// Checks that successive signer nonces sign with successive one-time keys, and that each signature verifies only under the public key
	/// of its batch.
	/// </summary>
	[Test]
	public void SignVerify_SuccessiveNonces_EverySignatureVerifiesUnderItsBatchKey(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w) {
		// Create a key, whose height gives the number of one-time keys in each batch
		var wams = BuildWAMS(ots, algorithm, w, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var batchLength = 1UL << privateKey.Height;
		var random = new Random(31337);

		// Sign a message of growing length with each nonce of the first four batches
		for (var nonce = 0UL; nonce < 4 * batchLength; nonce++) {
			var message = random.NextBytes((int)nonce * 16);
			var publicKey = wams.DerivePublicKey(privateKey, nonce);
			var signature = wams.Sign(privateKey, message, nonce);
			Assert.That(publicKey.BatchNo, Is.EqualTo(nonce / batchLength), $"Nonce {nonce} derived the key of another batch");
			Assert.That(signature[0], Is.EqualTo(privateKey.Height), $"Signature {nonce} carries another height");
			Assert.That(EndianBitConverter.Little.ToUInt16(signature, 1), Is.EqualTo(nonce % batchLength),
				$"Signature {nonce} carries another one-time key index");
			Assert.That(wams.Verify(signature, message, publicKey), Is.True, $"Signature {nonce} did not verify under the key of its batch");

			// The key of the next batch must not verify it
			var nextBatchKey = wams.DerivePublicKeyForBatch(privateKey, publicKey.BatchNo + 1);
			Assert.That(wams.Verify(signature, message, nextBatchKey), Is.False, $"Signature {nonce} verified under the key of the next batch");
		}
	}

	/// <summary>Checks that a signer nonce signs as the batch and one-time key index that it stands for.</summary>
	[Test]
	public void SignDigest_NonceAndBatchWithIndex_SignAlike(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(0, 1, 77)] int batch) {
		// Sign a digest with the nonce of each one-time key in the batch, then with the batch and the index
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var batchLength = 1 << privateKey.Height;
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, (ulong)batch, true);
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		for (var index = 0; index < batchLength; index++) {
			var byNonce = wams.SignDigest(privateKey, digest, (ulong)(batch * batchLength + index));
			var byIndex = wams.SignDigest(privateKey, digest, (ulong)batch, index);
			Assert.That(wams.VerifyDigest(byNonce, digest, publicKey.RawBytes), Is.True, $"The signature by nonce for index {index} did not verify");

			// A W-OTS# signature draws a new salt each time, so only its header and one-time public key are compared
			if (ots == AMSOTS.WOTS)
				Assert.That(byNonce, Is.EqualTo(byIndex), $"The nonce for index {index} signed differently");
			else
				Assert.That(byNonce.Take(3 + wams.MessageDigestLength), Is.EqualTo(byIndex.Take(3 + wams.MessageDigestLength)),
					$"The nonce for index {index} used another one-time key");
		}
	}

	#endregion

	#region Rejected Digests And Signatures

	/// <summary>
	/// Checks that signing refuses a digest of any length other than the scheme's digest length, the empty digest included, by signer nonce
	/// and by batch with one-time key index.
	/// </summary>
	[Test]
	public void SignDigest_DigestOfOtherLength_Throws(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm) {
		// Sign a digest of the scheme's digest length
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var size = wams.MessageDigestLength;
		var digest = new Random(31337).NextBytes(size * 2);
		Assert.That(() => wams.SignDigest(privateKey, digest.AsSpan(0, size), 1UL), Throws.Nothing, "A digest of the scheme's length was refused");
		Assert.That(() => wams.SignDigest(privateKey, digest.AsSpan(0, size), 0, 1), Throws.Nothing, "A digest of the scheme's length was refused");

		// Sign an empty digest, a digest one byte shorter or longer and a digest of twice the length
		foreach (var length in new[] { 0, size - 1, size + 1, size * 2 }) {
			Assert.That(() => wams.SignDigest(privateKey, digest.AsSpan(0, length), 1UL), Throws.ArgumentException, $"A {length}-byte digest was not refused by nonce");
			Assert.That(() => wams.SignDigest(privateKey, digest.AsSpan(0, length), 0, 1), Throws.ArgumentException, $"A {length}-byte digest was not refused by index");
		}
	}

	/// <summary>Checks that verification refuses a digest of any length other than the scheme's digest length, the empty digest included.</summary>
	[Test]
	public void VerifyDigest_DigestOfOtherLength_Throws(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm) {
		// Sign a digest of the scheme's digest length
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 0, true).RawBytes;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength * 2);
		var signature = wams.SignDigest(privateKey, digest.AsSpan(0, wams.MessageDigestLength), 0, 0);
		Assert.That(wams.VerifyDigest(signature, digest.AsSpan(0, wams.MessageDigestLength), publicKey), Is.True, "The signature did not verify its own digest");

		// Verify an empty digest, a digest one byte shorter or longer and a digest of twice the length
		foreach (var length in new[] { 0, wams.MessageDigestLength - 1, wams.MessageDigestLength + 1, wams.MessageDigestLength * 2 })
			Assert.That(() => wams.VerifyDigest(signature, digest.AsSpan(0, length), publicKey), Throws.ArgumentException,
				$"A {length}-byte digest was not refused");
	}

	/// <summary>Checks that a signature stops verifying when any bit of its digest is inverted.</summary>
	[Test]
	public void VerifyDigest_AnyDigestBitFlipped_ReturnsFalse(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w) {
		// Sign a digest
		var wams = BuildWAMS(ots, algorithm, w, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 0, true).RawBytes;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		var signature = wams.SignDigest(privateKey, digest, 0, 1);
		Assert.That(wams.VerifyDigest(signature, digest, publicKey), Is.True, "The signature did not verify its own digest");

		// Verify against each digest with one bit inverted
		for (var bit = 0; bit < digest.Length * 8; bit++) {
			var altered = (byte[])digest.Clone();
			altered[bit / 8] ^= (byte)(0x80 >> (bit % 8));
			Assert.That(wams.VerifyDigest(signature, altered, publicKey), Is.False, $"The signature verified the digest with bit {bit} inverted");
		}
	}

	/// <summary>Checks that only a signature of the exact length that its height byte gives is well formed, and that verification refuses any other.</summary>
	[Test]
	public void VerifyDigest_SignatureOfOtherLength_Throws(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm) {
		// Sign a digest
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 0, true).RawBytes;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		var signature = wams.SignDigest(privateKey, digest, 0, 1);
		Assert.That(wams.IsWellFormedSignature(signature), Is.True, "The unaltered signature is not well formed");
		Assert.That(wams.VerifyDigest(signature, digest, publicKey), Is.True, "The unaltered signature did not verify");

		// Build an empty signature, a cut one, an extended one and one whose height byte is one higher
		var higher = (byte[])signature.Clone();
		higher[0]++;
		var malformed = new[] { Array.Empty<byte>(), signature[..1], signature[..^1], signature.Append((byte)0).ToArray(), higher };

		// None of them is well formed, and verification refuses each
		foreach (var bytes in malformed) {
			Assert.That(wams.IsWellFormedSignature(bytes), Is.False, $"A malformed signature of {bytes.Length} bytes counts as well formed");
			Assert.That(() => wams.VerifyDigest(bytes, digest, publicKey), Throws.InvalidOperationException,
				$"A malformed signature of {bytes.Length} bytes was not refused");
		}
	}

	/// <summary>
	/// Checks that a signature stops verifying when any byte after its header is altered, in the one-time public key, the one-time
	/// signature or the authentication path.
	/// </summary>
	[Test]
	public void VerifyDigest_AnySignatureByteAlteredAfterHeader_ReturnsFalse(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(4, 8)] int w) {
		// Sign a digest
		var wams = BuildWAMS(ots, algorithm, w, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 0, true).RawBytes;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		var signature = wams.SignDigest(privateKey, digest, 0, 1);
		Assert.That(wams.VerifyDigest(signature, digest, publicKey), Is.True, "The unaltered signature did not verify");

		// Alter each byte after the three header bytes in turn, verify, then restore it
		for (var index = 3; index < signature.Length; index++) {
			signature[index] ^= 1;
			Assert.That(wams.VerifyDigest(signature, digest, publicKey), Is.False, $"The signature verified with byte {index} altered");
			signature[index] ^= 1;
		}
	}

	/// <summary>Checks that a signature does not verify when its header names another one-time key of the same batch.</summary>
	[Test]
	public void VerifyDigest_OtherKeyIndexInBatch_ReturnsFalse(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm) {
		// Sign a digest with the second one-time key of a batch
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 0, true).RawBytes;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		var signature = wams.SignDigest(privateKey, digest, 0, 1);
		Assert.That(wams.VerifyDigest(signature, digest, publicKey), Is.True, "The unaltered signature did not verify");

		// Write the index of every other one-time key of the batch into the header
		for (var index = 0; index < 1 << privateKey.Height; index++) {
			if (index == 1)
				continue;
			var altered = (byte[])signature.Clone();
			EndianBitConverter.Little.GetBytes((ushort)index).CopyTo(altered, 1);
			Assert.That(wams.VerifyDigest(altered, digest, publicKey), Is.False, $"The signature verified as one-time key {index}");
		}
	}

	/// <summary>
	/// Checks that a signature does not verify when its header names a one-time key at or beyond the length of its batch. Verification runs
	/// under a time limit, because it once never returned for such a header.
	/// </summary>
	[Test]
	public async Task VerifyDigest_KeyIndexOutsideBatch_ReturnsFalse(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm) {
		// Sign a digest with the second one-time key of a batch
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var batchLength = 1 << privateKey.Height;
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 0, true).RawBytes;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		var signature = wams.SignDigest(privateKey, digest, 0, 1);
		Assert.That(wams.VerifyDigest(signature, digest, publicKey), Is.True, "The unaltered signature did not verify");

		// Write the first index past the batch, the next one and several far beyond it into the header
		foreach (var index in new[] { batchLength, batchLength + 1, 255, 256, 0x8000, ushort.MaxValue }) {
			var altered = (byte[])signature.Clone();
			EndianBitConverter.Little.GetBytes((ushort)index).CopyTo(altered, 1);
			var verified = await Task.Run(() => wams.VerifyDigest(altered, digest, publicKey)).WaitAsync(VerificationTimeLimit);
			Assert.That(verified, Is.False, $"The signature verified as one-time key {index}");
		}
	}

	/// <summary>
	/// Checks that a signature does not verify when its header carries another height and its length matches that height, whichever one-time
	/// key it names. Verification runs under a time limit, as for a key index outside the batch.
	/// </summary>
	[Test]
	public async Task VerifyDigest_OtherHeightOfMatchingLength_ReturnsFalse(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm) {
		// Sign a digest with the second one-time key of a batch
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 0, true).RawBytes;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		var signature = wams.SignDigest(privateKey, digest, 0, 1);
		var lengthBeforePath = signature.Length - privateKey.Height * wams.MessageDigestLength;
		Assert.That(wams.VerifyDigest(signature, digest, publicKey), Is.True, "The unaltered signature did not verify");

		// Give the signature every other height, with an authentication path of that many hashes
		for (var height = 0; height <= byte.MaxValue; height++) {
			if (height == privateKey.Height)
				continue;
			var altered = new byte[lengthBeforePath + height * wams.MessageDigestLength];
			signature.AsSpan(0, Math.Min(signature.Length, altered.Length)).CopyTo(altered);
			altered[0] = (byte)height;
			Assert.That(wams.IsWellFormedSignature(altered), Is.True, $"The signature of height {height} is not well formed");

			// Verify it as the first one-time key, as its own, as a later one and as the last that a header can name
			foreach (var index in new[] { 0, 1, 3, ushort.MaxValue }) {
				EndianBitConverter.Little.GetBytes((ushort)index).CopyTo(altered, 1);
				var verified = await Task.Run(() => wams.VerifyDigest(altered, digest, publicKey)).WaitAsync(VerificationTimeLimit);
				Assert.That(verified, Is.False, $"The signature verified with height {height} as one-time key {index}");
			}
		}
	}

	/// <summary>
	/// Checks that signing refuses a one-time key index below zero or at and beyond the length of the batch, which is two to the power of
	/// the height, and that it does so before it derives the batch.
	/// </summary>
	[Test]
	public void SignDigest_KeyIndexOutsideBatch_Throws(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(0, 1, 2, 5)] int h) {
		// Sign with the last one-time key of a batch
		var wams = BuildWAMS(ots, algorithm, 4, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var batchLength = 1 << h;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		Assert.That(() => wams.SignDigest(privateKey, digest, 0, batchLength - 1), Throws.Nothing, "The last one-time key of the batch was refused");

		// Sign with indexes on either side of the batch, with a key that has derived no batch yet
		var unusedKey = wams.GeneratePrivateKey(Secret);
		foreach (var index in new[] { int.MinValue, -1, batchLength, batchLength + 1, int.MaxValue })
			Assert.That(
				() => wams.SignDigest(unusedKey, digest, 0, index),
				Throws.InstanceOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName)).EqualTo("otsIndex"),
				$"Index {index} was not refused");
		Assert.That(unusedKey.DerivedKeys, Is.Empty, "A batch was derived for a refused index");
	}

	/// <summary>
	/// Checks that signing refuses a one-time key index that the two index bytes of a signature cannot carry, which a height above 16
	/// allows, by index and by signer nonce. The refusal comes before the batch is derived.
	/// </summary>
	[Test]
	public void SignDigest_KeyIndexBeyondSignatureHeader_Throws(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(17, 20)] int h) {
		// Sign with the first index and the first nonce that need a third index byte, and with the last key of the batch
		var wams = BuildWAMS(ots, CHF.Blake2b_128, 4, h);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		Assert.That(() => wams.SignDigest(privateKey, digest, 0, ushort.MaxValue + 1), Throws.InstanceOf<ArgumentOutOfRangeException>());
		Assert.That(() => wams.SignDigest(privateKey, digest, (ulong)ushort.MaxValue + 1), Throws.InstanceOf<ArgumentOutOfRangeException>());
		Assert.That(() => wams.SignDigest(privateKey, digest, 0, (1 << h) - 1), Throws.InstanceOf<ArgumentOutOfRangeException>());
		Assert.That(privateKey.DerivedKeys, Is.Empty, "A batch was derived for a refused index");
	}

	/// <summary>
	/// Checks that a signature does not verify under bytes shorter or longer than a public key, and that such bytes are neither a public
	/// key of the private key nor parsed as one.
	/// </summary>
	[Test]
	public void VerifyDigest_PublicKeyOfOtherLength_ReturnsFalse(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm) {
		// Sign a digest
		var wams = BuildWAMS(ots, algorithm, 4, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 0, true).RawBytes;
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		var signature = wams.SignDigest(privateKey, digest, 0, 1);
		Assert.That(wams.VerifyDigest(signature, digest, publicKey), Is.True, "The signature did not verify under its own key");
		Assert.That(wams.IsPublicKey(privateKey, publicKey), Is.True, "The public key is not recognised");

		// Cut the public key to nothing, into its header, to its header and by one byte, and extend it by one byte and to twice its length
		foreach (var length in new[] { 0, 1, 15, 16, publicKey.Length - 1, publicKey.Length + 1, publicKey.Length * 2 }) {
			var bytes = new byte[length];
			publicKey.AsSpan(0, Math.Min(length, publicKey.Length)).CopyTo(bytes);
			Assert.That(wams.VerifyDigest(signature, digest, bytes), Is.False, $"The signature verified under {length} bytes");
			Assert.That(wams.IsPublicKey(privateKey, bytes), Is.False, $"{length} bytes count as a public key of the private key");
			Assert.That(wams.TryParsePublicKey(bytes, out _), Is.False, $"{length} bytes were read as a public key");
		}
	}

	/// <summary>Checks that a signature does not verify under the public key of another batch or of another private key.</summary>
	[Test]
	public void VerifyDigest_OtherPublicKey_ReturnsFalse(
		[Values(AMSOTS.WOTS, AMSOTS.WOTS_Sharp)] AMSOTS ots,
		[Values(CHF.SHA2_256, CHF.Blake2b_128)] CHF algorithm,
		[Values(1, 4, 8)] int w) {
		// Sign a digest in one batch of one key
		var wams = BuildWAMS(ots, algorithm, w, 2);
		var privateKey = wams.GeneratePrivateKey(Secret);
		var publicKey = wams.DerivePublicKeyForBatch(privateKey, 5, true);
		var digest = new Random(31337).NextBytes(wams.MessageDigestLength);
		var signature = wams.SignDigest(privateKey, digest, 5, 1);
		Assert.That(wams.VerifyDigest(signature, digest, publicKey.RawBytes), Is.True, "The signature did not verify under its own key");

		// Verify it under the key of another batch, then under the same batch of another private key
		var otherPrivateKey = wams.GeneratePrivateKey(Enumerable.Reverse(Secret).ToArray());
		Assert.That(wams.VerifyDigest(signature, digest, wams.DerivePublicKeyForBatch(privateKey, 6).RawBytes), Is.False, "The signature verified under another batch");
		Assert.That(wams.VerifyDigest(signature, digest, wams.DerivePublicKeyForBatch(otherPrivateKey, 5).RawBytes), Is.False,
			"The signature verified under another private key");
	}

	#endregion

}
