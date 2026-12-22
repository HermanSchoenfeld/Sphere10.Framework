// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Sphere10.Framework;

/// <summary>
/// W-OTS# scheme, a salt-hardened W-OTS variant that facilitates shorter/faster hash functions.
/// </summary>
public class WOTSSharp : WOTS {

	public WOTSSharp()
		: this(WOTSSharp.Configuration.Default) {
	}

	public WOTSSharp(int w, bool usePublicKeyHashOptimization = false)
		: this(w, Configuration.Default.HashFunction, usePublicKeyHashOptimization) {
	}

	public WOTSSharp(int w, CHF hashFunction, bool usePublicKeyHashOptimization = false)
		: this(new Configuration(w, hashFunction, usePublicKeyHashOptimization)) {
	}

	public WOTSSharp(Configuration config)
		: base(config) {
	}

	/// <summary>
	/// Signs a message digest with a one-time private key and a new random salt. The digest must be exactly
	/// <see cref="OTSConfig.DigestSize"/> bytes long.
	/// </summary>
	public override byte[,] SignDigest(byte[,] privateKey, ReadOnlySpan<byte> digest)
		=> SignDigest(privateKey, digest, Tools.Crypto.GenerateCryptographicallyRandomBytes(digest.Length));

	/// <summary>
	/// Signs a message digest with a one-time private key and the caller's salt. The digest and the salt must each be exactly
	/// <see cref="OTSConfig.DigestSize"/> bytes long.
	/// </summary>
	public byte[,] SignDigest(byte[,] privateKey, ReadOnlySpan<byte> digest, ReadOnlySpan<byte> seed) {
		// Refuse a digest of another length, whose salt would not fill or would not fit the salt row of the signature
		Guard.Argument(digest.Length == Config.DigestSize, nameof(digest), $"Message digest must be {Config.DigestSize} bytes");
		Guard.Argument(seed.Length == digest.Length, nameof(seed), "Must be same size as digest");

		// Sign the salted digest, then store the salt in the last row of the signature
		var wotsSig = base.SignDigest(privateKey, HMAC(digest, seed));
		Debug.Assert(wotsSig.Length == Config.SignatureSize.Length * Config.SignatureSize.Width);
		seed.CopyTo(wotsSig.GetRow(Config.SignatureSize.Length - 1)); // concat seed to sig
		return wotsSig;
	}

	/// <summary>
	/// Verifies a signature of a message digest under a one-time public key, with the salt that the signature carries. The digest must
	/// be exactly <see cref="OTSConfig.DigestSize"/> bytes long, as signing requires.
	/// </summary>
	public override bool VerifyDigest(byte[,] signature, byte[,] publicKey, ReadOnlySpan<byte> digest) {
		// Refuse a digest of another length, which no signature covers
		Guard.Argument(digest.Length == Config.DigestSize, nameof(digest), $"Message digest must be {Config.DigestSize} bytes");

		// Salt the digest with the last row of the signature, then verify as W-OTS
		Debug.Assert(signature.Length == Config.SignatureSize.Length * Config.SignatureSize.Width);
		var seed = signature.GetRow(Config.SignatureSize.Length - 1);
		return base.VerifyDigest(signature, publicKey, HMAC(digest, seed));
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private byte[] SMAC(ReadOnlySpan<byte> message, ReadOnlySpan<byte> seed)
		=> HMAC(ComputeMessageDigest(message), seed);

	private byte[] HMAC(ReadOnlySpan<byte> digest, ReadOnlySpan<byte> seed) {
		using (Hashers.EnterBorrowHasherScope(Config.HashFunction, out var hasher)) {
			hasher.Transform(seed);
			hasher.Transform(digest);
			var innerHash = hasher.GetResult();
			hasher.Transform(seed);
			hasher.Transform(innerHash);
			return hasher.GetResult();
		}
	}


	public new class Configuration : WOTS.Configuration {
		public new static readonly Configuration Default;

		static Configuration() => Default = new Configuration(4, CHF.Blake2b_128, true);

		public Configuration()
			: this(Default.W, Default.HashFunction, Default.UsePublicKeyHashOptimization) {
		}

		public Configuration(int w, CHF hasher, bool usePubKeyHashOptimization)
			: base(
				CheckW(w),
				hasher,
				usePubKeyHashOptimization,
				AMSOTS.WOTS_Sharp,
				Hashers.GetDigestSizeBytes(hasher),
				new OTSKeySize(
					Hashers.GetDigestSizeBytes(hasher),
					(int)Math.Ceiling(256.0 / w) + (int)Math.Floor(Math.Log(((1 << w) - 1) * (256 / w), 1 << w)) + 1
				),
				new OTSKeySize(
					Hashers.GetDigestSizeBytes(hasher),
					usePubKeyHashOptimization ? 1 : (int)Math.Ceiling(256.0 / w) + (int)Math.Floor(Math.Log(((1 << w) - 1) * (256 / w), 1 << w)) + 1
				),
				new OTSKeySize(
					Hashers.GetDigestSizeBytes(hasher),
					(int)Math.Ceiling(256.0 / w) + (int)Math.Floor(Math.Log(((1 << w) - 1) * (256 / w), 1 << w)) + 1 + 1 // Adds extra row for seed here
				)
			) {
		}
	}
}

