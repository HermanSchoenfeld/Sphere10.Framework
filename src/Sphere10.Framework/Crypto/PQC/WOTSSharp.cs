// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;

namespace Sphere10.Framework;

/// <summary>
/// W-OTS# scheme, a salt-hardened W-OTS variant that facilitates shorter/faster hash functions. It signs the hash of a salt followed by the
/// message itself, of any length, and carries the salt in the last row of the signature. Since the salt precedes the whole message in the
/// hash, a collision of message hashes found ahead of time does not carry a signature to another message, so forging one takes a second
/// preimage of the salted hash however short the hash is.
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
	/// Signs a message of any length with a one-time private key and a salt derived as the hash of the key followed by the message, so that
	/// signing one message again gives the same signature and never signs a second salted value with the key. The message digest of
	/// W-OTS# is the message itself, which <see cref="WOTS.Sign"/> passes here unchanged.
	/// </summary>
	public override byte[,] SignDigest(byte[,] privateKey, ReadOnlySpan<byte> digest)
		=> SignDigest(privateKey, digest, Hashers.JoinHash(Config.HashFunction, privateKey.AsFlatSpan(), digest));

	/// <summary>
	/// Signs a message of any length with a one-time private key and the caller's salt, which must be exactly
	/// <see cref="OTSConfig.DigestSize"/> bytes long. A caller's salt must never repeat a salt that the key signed another message with.
	/// </summary>
	public byte[,] SignDigest(byte[,] privateKey, ReadOnlySpan<byte> digest, ReadOnlySpan<byte> seed) {
		// Refuse a salt that would not fill or would not fit the salt row of the signature
		Guard.Argument(seed.Length == Config.DigestSize, nameof(seed), $"Salt must be {Config.DigestSize} bytes");

		// Sign the hash of the salt followed by the message as W-OTS, then store the salt in the last row of the signature
		var wotsSig = base.SignDigest(privateKey, Hashers.JoinHash(Config.HashFunction, seed, digest));
		Debug.Assert(wotsSig.Length == Config.SignatureSize.Length * Config.SignatureSize.Width);
		seed.CopyTo(wotsSig.GetRow(Config.SignatureSize.Length - 1));
		return wotsSig;
	}

	/// <summary>
	/// Verifies a signature of a message of any length under a one-time public key, with the salt that the signature carries in its last row.
	/// </summary>
	public override bool VerifyDigest(byte[,] signature, byte[,] publicKey, ReadOnlySpan<byte> digest) {
		// Hash the salt in the last row of the signature followed by the message, then verify as W-OTS
		Debug.Assert(signature.Length == Config.SignatureSize.Length * Config.SignatureSize.Width);
		var seed = signature.GetRow(Config.SignatureSize.Length - 1);
		return base.VerifyDigest(signature, publicKey, Hashers.JoinHash(Config.HashFunction, seed, digest));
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
				CHF.ConcatBytes, // The message digest is the message itself, which signing salts and hashes
				usePubKeyHashOptimization,
				AMSOTS.WOTS_Sharp,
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
					CalculateKeyRows(w, Hashers.GetDigestSizeBytes(hasher)) + 1 // Adds extra row for seed here
				)
			) {
		}
	}
}

