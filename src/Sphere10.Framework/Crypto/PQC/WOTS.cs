// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Runtime.CompilerServices;

namespace Sphere10.Framework;

/// <summary>
/// Winternitz One-Time Signature scheme (W-OTS).
/// </summary>
public class WOTS : IOTSAlgorithm<WOTS.Configuration> {

	public WOTS()
		: this(Configuration.Default) {
	}

	public WOTS(int w, bool usePublicKeyHashOptimization = false)
		: this(w, Configuration.Default.HashFunction, usePublicKeyHashOptimization) {
	}

	public WOTS(int w, CHF hashFunction, bool usePublicKeyHashOptimization = false)
		: this(new Configuration(w, hashFunction, usePublicKeyHashOptimization)) {
	}

	public WOTS(Configuration config) => Config = (Configuration)config.Clone();

	public Configuration Config { get; }

	public void SerializeParameters(Span<byte> buffer) => buffer[0] = (byte)Config.W;

	public byte[,] GeneratePrivateKey()
		=> GenerateKeys().PrivateKey;

	public byte[,] DerivePublicKey(byte[,] privateKey) {
		var publicKey = new byte[Config.KeySize.Length, Config.KeySize.Width];
		for (var i = 0; i < Config.KeySize.Length; i++) {
			publicKey.SetRow(i, Hashers.Iterate(Config.HashFunction, privateKey.GetRow(i), Config.ChainLength));
		}
		return Config.UsePublicKeyHashOptimization ? ToOptimizedPublicKey(publicKey) : publicKey;
	}

	public OTSKeyPair GenerateKeys()
		=> GenerateKeys(Tools.Crypto.GenerateCryptographicallyRandomBytes(Config.DigestSize - 1));

	/// <summary>
	/// Generates a one-time key pair from a seed. Each private row is the double hash of the row number followed by the seed. Row
	/// numbers below 256 take one byte and higher row numbers two bytes, little endian, so that no two rows of a key share their input.
	/// </summary>
	public OTSKeyPair GenerateKeys(ReadOnlySpan<byte> seed) {
		// Prepare inputs with room for a one-byte and a two-byte row number before the seed
		var shortInput = new byte[seed.Length + 1];
		var longInput = new byte[seed.Length + 2];
		seed.CopyTo(shortInput.AsSpan(1));
		seed.CopyTo(longInput.AsSpan(2));

		// Hash each row number with the seed
		return GenerateKeys(row => {
			if (row < 256) {
				shortInput[0] = (byte)row;
				return Hashers.Iterate(Config.HashFunction, shortInput, 2);
			}
			longInput[0] = (byte)row;
			longInput[1] = (byte)(row >> 8);
			return Hashers.Iterate(Config.HashFunction, longInput, 2);
		});
	}

	/// <summary>
	/// Generates a one-time key pair whose private rows come from the given generator. The generator is called once per row with the
	/// row number and must give exactly <see cref="OTSConfig.DigestSize"/> bytes each time.
	/// </summary>
	public OTSKeyPair GenerateKeys(Func<int, byte[]> gen) {
		var priv = new byte[Config.KeySize.Length, Config.KeySize.Width];
		var pub = new byte[Config.KeySize.Length, Config.KeySize.Width]; // actual W-OTS pubkey is same size as priv key, we may optimize below
		for (var i = 0; i < Config.KeySize.Length; i++) {
			var randomBytes = gen(i);
			Guard.Argument(randomBytes is not null && randomBytes.Length == Config.KeySize.Width, nameof(gen), $"Must give rows of {Config.KeySize.Width} bytes");
			priv.SetRow(i, randomBytes);
			pub.SetRow(i, Hashers.Iterate(Config.HashFunction, randomBytes, Config.ChainLength));
		}

		IFuture<byte[]> pubKeyHash;
		if (Config.UsePublicKeyHashOptimization) {
			pub = ToOptimizedPublicKey(pub);
			pubKeyHash = ExplicitFuture<byte[]>.For(pub.ToFlatArray());
		} else {
			pubKeyHash = LazyLoad<byte[]>.From(() => ToOptimizedPublicKey(pub).ToFlatArray());
		}

		return new OTSKeyPair(priv, pub, pubKeyHash);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public virtual byte[,] Sign(byte[,] privateKey, ReadOnlySpan<byte> message)
		=> SignDigest(privateKey, ComputeMessageDigest(message));

	/// <summary>
	/// Signs a message digest with a one-time private key. The digest must be exactly <see cref="OTSConfig.DigestSize"/> bytes long.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public virtual byte[,] SignDigest(byte[,] privateKey, ReadOnlySpan<byte> digest) {
		// Refuse a digest of another length, since a shorter one would sign as the same digest padded with zeros
		Guard.Argument(digest.Length == Config.DigestSize, nameof(digest), $"Message digest must be {Config.DigestSize} bytes");

		// Sign the digest (and build the checksum in process)
		var signature = new byte[Config.SignatureSize.Length, Config.SignatureSize.Width];
		uint checksum = 0U;
		for (var i = 0; i < Config.SignatureDigits; i++) {
			var signValue = (int)Bits.ReadBinaryNumber(digest, Config.W * i, Config.W, IterateDirection.LeftToRight);
			var c = Config.ChainLength - signValue;
			checksum += (uint)c;
			signature.SetRow(i, Hashers.Iterate(Config.HashFunction, privateKey.GetRow(i), c));
		}

		// Sign the checksum
		Span<byte> checksumBytes = stackalloc byte[4];
		Bits.WriteBinaryNumber(checksum, checksumBytes, 0, 32, IterateDirection.LeftToRight);
		for (var i = 0; i < Config.ChecksumDigits; i++) {
			var signValue = (int)Bits.ReadBinaryNumber(checksumBytes, Config.W * i, Config.W, IterateDirection.LeftToRight);
			var c = Config.ChainLength - signValue;
			var row = Config.SignatureDigits + i;
			signature.SetRow(row, Hashers.Iterate(Config.HashFunction, privateKey.GetRow(row), c));
		}

		return signature;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Verify(byte[,] signature, byte[,] publicKey, ReadOnlySpan<byte> message)
		=> VerifyDigest(signature, publicKey, ComputeMessageDigest(message));

	/// <summary>
	/// Verifies a signature of a message digest under a one-time public key. The digest must be exactly
	/// <see cref="OTSConfig.DigestSize"/> bytes long, as signing requires.
	/// </summary>
	public virtual bool VerifyDigest(byte[,] signature, byte[,] publicKey, ReadOnlySpan<byte> digest) {
		// Refuse a digest of another length, since a shorter one would verify as the same digest padded with zeros
		Guard.Argument(digest.Length == Config.DigestSize, nameof(digest), $"Message digest must be {Config.DigestSize} bytes");

		// Verify Digest
		var verify = new byte[Config.KeySize.Length, Config.KeySize.Width];
		uint checksum = 0U;
		for (var i = 0; i < Config.SignatureDigits; i++) {
			var signValue = (int)Bits.ReadBinaryNumber(digest, Config.W * i, Config.W, IterateDirection.LeftToRight);
			var c = Config.ChainLength - signValue;
			checksum += (uint)c;
			verify.SetRow(i, Hashers.Iterate(Config.HashFunction, signature.GetRow(i), signValue));
		}

		// Verify checksum
		Span<byte> checksumBytes = stackalloc byte[4];
		Bits.WriteBinaryNumber(checksum, checksumBytes, 0, 32, IterateDirection.LeftToRight);
		for (var i = 0; i < Config.ChecksumDigits; i++) {
			var signValue = (int)Bits.ReadBinaryNumber(checksumBytes, Config.W * i, Config.W, IterateDirection.LeftToRight);
			var row = Config.SignatureDigits + i;
			verify.SetRow(row, Hashers.Iterate(Config.HashFunction, signature.GetRow(row), signValue));
		}

		return (Config.UsePublicKeyHashOptimization ? this.ComputeKeyHash(verify) : verify.AsFlatSpan()).SequenceEqual(publicKey.AsFlatSpan());
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void ComputeKeyHash(byte[,] key, Span<byte> result) => ComputeKeyHash(key.AsFlatSpan(), result);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void ComputeKeyHash(ReadOnlySpan<byte> key, Span<byte> result) => Hashers.Hash(Config.HashFunction, key, result);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected byte[,] ToOptimizedPublicKey(byte[,] publicKey) {
		var publicKeyHash = new byte[1, Config.DigestSize];
		ComputeKeyHash(publicKey, publicKeyHash.AsFlatSpan());
		return publicKeyHash;
	}

	/// <summary>Hashes a message to the digest that the scheme signs, under <see cref="OTSConfig.MessageDigestHashFunction"/>.</summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public byte[] ComputeMessageDigest(ReadOnlySpan<byte> message)
		=> Hashers.Hash(Config.MessageDigestHashFunction, message);


	public class Configuration : OTSConfig {
		public static readonly Configuration Default;

		static Configuration() => Default = new Configuration(8, CHF.SHA2_256, false);

		public Configuration() : this(Default.W, Default.HashFunction, Default.UsePublicKeyHashOptimization) {
		}

		public Configuration(int w, CHF hasher, bool usePubKeyHashOptimization)
			: this(
				CheckW(w),
				hasher,
				hasher,
				usePubKeyHashOptimization,
				AMSOTS.WOTS,
				Hashers.GetDigestSizeBytes(hasher),
				new OTSKeySize(
					Hashers.GetDigestSizeBytes(hasher),
					CalculateKeyRows(w, Hashers.GetDigestSizeBytes(hasher))
				),
				new OTSKeySize(
					Hashers.GetDigestSizeBytes(hasher),
					usePubKeyHashOptimization ? 1 : CalculateKeyRows(w, Hashers.GetDigestSizeBytes(hasher))
				),
				new OTSKeySize(
					Hashers.GetDigestSizeBytes(hasher),
					CalculateKeyRows(w, Hashers.GetDigestSizeBytes(hasher))
				)
			) {
		}

		/// <summary>
		/// Gives back a Winternitz parameter that is in range. Constructors pass theirs through this first, since they size
		/// the keys from it before their own body can refuse it.
		/// </summary>
		protected static int CheckW(int w) {
			Guard.ArgumentInRange(w, 1, 16, nameof(w));
			return w;
		}

		/// <summary>
		/// Calculates how many digits of <paramref name="w"/> bits cover a digest of <paramref name="digestSize"/> bytes, the last digit
		/// padded with zeros when the bits do not divide evenly.
		/// </summary>
		protected static int CalculateSignatureDigits(int w, int digestSize) => (digestSize * 8 + w - 1) / w;

		/// <summary>
		/// Calculates how many digits of <paramref name="w"/> bits hold the largest checksum, which is every signature digit at zero, so
		/// the number of signature digits times the length of a chain.
		/// </summary>
		protected static int CalculateChecksumDigits(int w, int signatureDigits) {
			// Count the digits of the largest checksum in base 2^w
			var digits = 0;
			for (var remaining = (long)signatureDigits * ((1 << w) - 1); remaining > 0; remaining >>= w)
				digits++;
			return digits;
		}

		/// <summary>
		/// Calculates how many rows a key has, one per signature digit and one per checksum digit, for a digest of
		/// <paramref name="digestSize"/> bytes.
		/// </summary>
		protected static int CalculateKeyRows(int w, int digestSize) {
			var signatureDigits = CalculateSignatureDigits(w, digestSize);
			return signatureDigits + CalculateChecksumDigits(w, signatureDigits);
		}

		protected Configuration(int w, CHF hasher, CHF messageDigestHasher, bool usePubKeyHashOptimization, AMSOTS id, int digestSize, OTSKeySize keySize,
			OTSKeySize publicKeySize, OTSKeySize signatureSize)
			: base(id, hasher, messageDigestHasher, digestSize, usePubKeyHashOptimization, keySize, publicKeySize, signatureSize) {
			Guard.ArgumentInRange(w, 1, 16, nameof(w));
			W = (byte)w;
			ChainLength = (1 << w) - 1; // 2^w - 1 (length of Winternitz chain)
			SignatureDigits = CalculateSignatureDigits(w, digestSize); // one chain per digit of the digest
			ChecksumDigits = CalculateChecksumDigits(w, SignatureDigits); // digits of the largest checksum in base 2^w
		}

		public int W { get; }

		public int ChainLength { get; }

		public int SignatureDigits { get; }

		public int ChecksumDigits { get; }

		public override object Clone()
			=> new Configuration(W, HashFunction, MessageDigestHashFunction, UsePublicKeyHashOptimization, AMSID, DigestSize, KeySize, PublicKeySize, SignatureSize);

	}

}

