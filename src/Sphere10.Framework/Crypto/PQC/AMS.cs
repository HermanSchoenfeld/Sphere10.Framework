// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Sphere10.Framework;

public class AMS : DigitalSignatureSchemeBase<AMS.PrivateKey, AMS.PublicKey> {
	/// <summary>The greatest height, whose batch of 65,536 one-time keys the two index bytes of a signature can still name.</summary>
	public const int MaxHeight = 16;
	public const byte Version = 1;

	/// <summary>The length in bytes of a private key.</summary>
	private const int PrivateKeyLength = 64;

	/// <summary>The offset in a private key of the identifier of its one-time scheme.</summary>
	private const int PrivateKeyOTSOffset = 1;

	/// <summary>The offset in a private key of its height, where a batch holds two to the power of the height one-time keys.</summary>
	private const int PrivateKeyHeightOffset = 3;

	/// <summary>The offset in a private key of the parameters of its one-time scheme.</summary>
	private const int PrivateKeyParametersOffset = 4;

	/// <summary>The length in bytes of the secret that ends a private key.</summary>
	private const int PrivateKeySecretLength = 32;

	/// <summary>The length in bytes of the key code, batch number and spam code that precede the batch root in a public key.</summary>
	private const int PublicKeyHeaderLength = 16;

	private readonly IOTSAlgorithm _ots;

	/// <summary>A private key of this scheme without its height and secret, which holds the one-time scheme and its parameters.</summary>
	private readonly byte[] _privateKeyTemplate;

	public AMS(AMSOTS ots)
		: this(InstantiateOTSAlgorithm(ots)) {
	}

	public AMS(AMSOTS ots, int h)
		: this(InstantiateOTSAlgorithm(ots), h) {
	}

	public AMS(IOTSAlgorithm algorithm)
		: this(algorithm, Configuration.DefaultHeight) {
	}

	public AMS(IOTSAlgorithm algorithm, int h)
		: this(algorithm, new Configuration(algorithm.Config, h)) {
	}

	public AMS(IOTSAlgorithm algorithm, Configuration config)
		: base(algorithm.Config.MessageDigestHashFunction) {
		Config = config;
		_ots = algorithm;
		Traits = Traits | DigitalSignatureSchemeTraits.PQC;

		// Write the version, the one-time scheme and its parameters once, for key generation and for recognising this scheme's keys
		_privateKeyTemplate = new byte[PrivateKeyLength];
		_privateKeyTemplate[0] = Version;
		EndianBitConverter.Little.WriteTo((byte)_ots.Config.AMSID, _privateKeyTemplate, PrivateKeyOTSOffset);
		_ots.SerializeParameters(_privateKeyTemplate.AsSpan(PrivateKeyParametersOffset, PrivateKeyLength - PrivateKeySecretLength - PrivateKeyParametersOffset));
	}

	public Configuration Config { get; }

	public override IIESAlgorithm IES => throw new NotSupportedException("PQC algorithms have no known IES algorithms");

	public override bool TryParsePublicKey(ReadOnlySpan<byte> bytes, out PublicKey publicKey)
		=> PublicKey.TryParse(bytes, _ots.Config.HashFunction, out publicKey);

	/// <summary>
	/// Reads a private key of this scheme from its bytes. Bytes that are not a private key, or that name another one-time scheme or other
	/// parameters of it, are not a key of this scheme.
	/// </summary>
	public override bool TryParsePrivateKey(ReadOnlySpan<byte> bytes, out PrivateKey privateKey) {
		// Read the key, then refuse it when it was made for another one-time scheme, under which it would derive other keys
		if (PrivateKey.TryParse(bytes, _ots.Config.HashFunction, out privateKey) && IsKeyOfThisScheme(privateKey))
			return true;

		privateKey = null;
		return false;
	}

	/// <summary>
	/// Tells whether a private key names this scheme's one-time scheme and its parameters, as this scheme's key generation writes them.
	/// </summary>
	public bool IsKeyOfThisScheme(PrivateKey privateKey) {
		var rawBytes = privateKey.RawBytes.AsSpan();
		var template = _privateKeyTemplate.AsSpan();
		return rawBytes[PrivateKeyOTSOffset..PrivateKeyHeightOffset].SequenceEqual(template[PrivateKeyOTSOffset..PrivateKeyHeightOffset])
			&& rawBytes[PrivateKeyParametersOffset..^PrivateKeySecretLength].SequenceEqual(template[PrivateKeyParametersOffset..^PrivateKeySecretLength]);
	}

	/// <summary>
	/// Creates a private key from a 256-bit secret. The key holds the version, the identifier of the one-time scheme, the height of this
	/// scheme, the parameters of the one-time scheme and the secret.
	/// </summary>
	public override PrivateKey GeneratePrivateKey(ReadOnlySpan<byte> secret) {
		// Refuse a secret of another length
		if (secret.Length != PrivateKeySecretLength)
			throw new ArgumentException("Must be 256-bit value", nameof(secret));

		// Copy the header, add the height, then the secret into the last bytes
		var rawBytes = (byte[])_privateKeyTemplate.Clone();
		rawBytes[PrivateKeyHeightOffset] = (byte)Config.H;
		secret.CopyTo(rawBytes.AsSpan(^PrivateKeySecretLength));
		return new PrivateKey(rawBytes, _ots.Config.HashFunction);
	}

	public override PublicKey DerivePublicKey(PrivateKey privateKey, ulong signerNonce) {
		var batchLength = 1U << privateKey.Height;
		var batchNo = signerNonce / batchLength;
		return DerivePublicKeyForBatch(privateKey, batchNo, true);
	}

	/// <summary>
	/// Derives the public key of a batch of a private key of this scheme, and remembers the batch in the key when asked.
	/// </summary>
	public PublicKey DerivePublicKeyForBatch(PrivateKey privateKey, ulong batchNo, bool rememberBatch = false) {
		// Refuse the key of another scheme
		Guard.Argument(IsKeyOfThisScheme(privateKey), nameof(privateKey), "Private key belongs to another scheme");

		// Derive the batch, and remember it when asked
		var publicKeyWithBatch = DerivePublicKeyWithBatch(privateKey, batchNo);
		if (rememberBatch)
			privateKey.RememberDerivedKey(publicKeyWithBatch);
		return new PublicKey(publicKeyWithBatch.RawBytes);
	}

	/// <summary>
	/// Tells whether the bytes are the public key of one of the private key's batches. Bytes of any length other than that of a public
	/// key are not.
	/// </summary>
	public override bool IsPublicKey(PrivateKey privateKey, ReadOnlySpan<byte> publicKeyBytes) {
		// Refuse the key of another scheme
		Guard.Argument(IsKeyOfThisScheme(privateKey), nameof(privateKey), "Private key belongs to another scheme");

		// Bytes of another length hold no batch number to look up
		if (publicKeyBytes.Length != PublicKeyHeaderLength + _ots.Config.DigestSize)
			return false;

		// Compare with the public key of the batch that the bytes name
		var batchNo = PublicKey.ExtractBatchNo(publicKeyBytes);
		return
			privateKey.KeyCode == PublicKey.ExtractKeyCode(publicKeyBytes) &&
			CalculateSpamCode(privateKey, batchNo) == PublicKey.ExtractSpamCode(publicKeyBytes) &&
			DerivePublicKeyForBatch(privateKey, batchNo).RawBytes.AsSpan().SequenceEqual(publicKeyBytes);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public byte[] Sign(PrivateKey privateKey, ReadOnlySpan<byte> message, ulong batchNo, int otsIndex) {
		var messageDigest = CalculateMessageDigest(message);
		return SignDigest(privateKey, messageDigest, batchNo, otsIndex);
	}

	public override byte[] SignDigest(PrivateKey privateKey, ReadOnlySpan<byte> messageDigest, ulong signerNonce) {
		var (batchNo, otsIndex) = GetOTSIndex(privateKey.Height, signerNonce);
		return SignDigest(privateKey, messageDigest, batchNo, otsIndex);
	}

	/// <summary>
	/// Signs a message digest with the one-time key at an index of a batch. The key must be a key of this scheme. The digest must be
	/// exactly <see cref="MessageDigestLength"/> bytes long, the length of the message digest that the one-time scheme signs and the only
	/// length that verification accepts, or of any length when that is 0 because the one-time scheme signs the message itself, as W-OTS#
	/// does. The index must name a one-time key of the batch.
	/// </summary>
	public byte[] SignDigest(PrivateKey privateKey, ReadOnlySpan<byte> messageDigest, ulong batchNo, int otsIndex) {
		// Refuse the key of another scheme, a digest of another length and an index outside the batch before any batch is derived
		Guard.Argument(IsKeyOfThisScheme(privateKey), nameof(privateKey), "Private key belongs to another scheme");
		Guard.Argument(IsMessageDigestLength(messageDigest.Length), nameof(messageDigest), $"Message digest must be {_ots.Config.MessageDigestSize} bytes");
		var lastIndex = (1 << privateKey.Height) - 1;
		Guard.ArgumentInRange(otsIndex, 0, lastIndex, nameof(otsIndex), $"One-time key index must be in range [0 - {lastIndex}]");

		// Append header
		var builder = new ByteArrayBuilder();
		builder.Append(privateKey.Height);
		builder.Append(EndianBitConverter.Little.GetBytes((ushort)otsIndex));

		// Take the batch that the key remembers, or derive and remember it
		if (!privateKey.DerivedKeys.TryGetValue(batchNo, out var publicKeyWithBatch)) {
			publicKeyWithBatch = DerivePublicKeyWithBatch(privateKey, batchNo);
			privateKey.RememberDerivedKey(publicKeyWithBatch);
		}
		var otsPubKey =
			Config.OTS.UsePublicKeyHashOptimization ? publicKeyWithBatch.Batch.GetValue(MerkleCoordinate.LeafAt(otsIndex)) : this.GetOTSKeys(privateKey, batchNo, otsIndex).PublicKey.AsFlatSpan();

		Debug.Assert(otsPubKey.Length == Config.OTS.PublicKeySize.Length * Config.OTS.PublicKeySize.Width);
		builder.Append(otsPubKey);

		// Derive the individual private key again
		// NOTE: possibility to optimize here if we want to cache ephemeral OTS private key, but large in memory
		var otsKey = GetOTSKeys(privateKey, batchNo, otsIndex);

		// Perform the OTS sig
		var otsSig = _ots.SignDigest(otsKey.PrivateKey, messageDigest).ToFlatArray();
		Debug.Assert(otsSig.Length == _ots.Config.SignatureSize.Length * _ots.Config.SignatureSize.Width);
		builder.Append(otsSig);

		// Append merkle-existence proof of pubKey in Batch (will always be 2^h hashes)
		var authPath = publicKeyWithBatch.Batch.GenerateExistenceProof(otsIndex).ToArray();
		foreach (var bytes in authPath) {
			builder.Append(bytes);
		}

		var sig = builder.ToArray();
		return sig;
	}

	/// <summary>
	/// Verifies a signature of a message digest under the public key of a batch. The digest must be exactly
	/// <see cref="MessageDigestLength"/> bytes long, as signing requires, or of any length when that is 0. A signature whose header names a
	/// one-time key outside its batch does not verify, and nothing verifies under bytes of any length other than that of a public key.
	/// </summary>
	public override bool VerifyDigest(ReadOnlySpan<byte> signature, ReadOnlySpan<byte> digest, ReadOnlySpan<byte> publicKey) {
		// Refuse a digest of another length and a signature whose length does not match its height
		Guard.Argument(IsMessageDigestLength(digest.Length), nameof(digest), $"Message digest must be {_ots.Config.MessageDigestSize} bytes");
		Guard.Ensure(IsWellFormedSignature(signature), "Not a valid AMS signature");

		// Bytes of another length hold no batch root to verify against
		if (publicKey.Length != PublicKeyHeaderLength + _ots.Config.DigestSize)
			return false;

		// Read the header, where a batch of this height has no one-time key at an index of its length or beyond
		var reader = new ByteSpanReader(EndianBitConverter.Little);
		var height = reader.ReadByte(signature);
		var otsIndex = reader.ReadUInt16(signature);
		var batchLength = 1 << height;
		if (otsIndex >= batchLength)
			return false;

		// Read the one-time public key, the one-time signature and the authentication path
		var otsPubKey = reader.ReadBytes2D(signature, _ots.Config.PublicKeySize.Length, _ots.Config.PublicKeySize.Width);
		var otsSig = reader.ReadBytes2D(signature, _ots.Config.SignatureSize.Length, _ots.Config.SignatureSize.Width);
		var proof = new byte[height][];
		for (var i = 0; i < proof.Length; i++)
			proof[i] = reader.ReadBytes(signature, _ots.Config.DigestSize);

		// OTS Key must exist in batch
		var otsPubKeyHash = Config.OTS.UsePublicKeyHashOptimization ? otsPubKey.AsFlatSpan() : _ots.ComputeKeyHash(otsPubKey);
		if (!MerkleMath.VerifyExistenceProof(_ots.Config.HashFunction, PublicKey.ExtractBatchRoot(publicKey).ToArray(), MerkleSize.FromLeafCount(batchLength), MerkleCoordinate.LeafAt(otsIndex), otsPubKeyHash, proof))
			return false;

		// OTS sig must be valid
		return _ots.VerifyDigest(otsSig, otsPubKey, digest);
	}

	public bool IsWellFormedSignature(ReadOnlySpan<byte> signature) {
		if (signature.IsEmpty)
			return false;
		var h = signature[0];
		return signature.Length == (
			3
			+ (_ots.Config.PublicKeySize.Length * _ots.Config.PublicKeySize.Width)
			+ (_ots.Config.SignatureSize.Length * _ots.Config.SignatureSize.Width)
			+ h * _ots.Config.DigestSize);
	}

	/// <summary>
	/// Derives the public key of a batch together with the Merkle tree of the batch's one-time keys.
	/// </summary>
	private PublicKeyWithBatch DerivePublicKeyWithBatch(PrivateKey privateKey, ulong batchNo) {
		var batch = CalculateBatch(privateKey, batchNo, out var spamCode);
		var rawPubKey = Tools.Array.Concat<byte>(
			EndianBitConverter.Little.GetBytes((uint)privateKey.KeyCode),
			EndianBitConverter.Little.GetBytes((ulong)batchNo),
			EndianBitConverter.Little.GetBytes((uint)spamCode),
			batch.Root
		);
		return new PublicKeyWithBatch(rawPubKey, batch);
	}

	private IMerkleTree CalculateBatch(PrivateKey privateKey, ulong batchNo, out uint spamCode) {
		var batchSize = 1 << privateKey.Height;
		var batchLeafs = new byte[batchSize][];
		Parallel.For(0, batchSize, i => { batchLeafs[i] = GetOTSKeys(privateKey, batchNo, i).PublicKeyHash.Value; });
		spamCode = CalculateSpamCode(batchLeafs[0]);
		var merkleTree = new SimpleMerkleTree(_ots.Config.HashFunction);
		merkleTree.Leafs.AddRange(batchLeafs);
		return merkleTree;
	}

	private uint CalculateSpamCode(PrivateKey privateKey, ulong batchNo)
		=> CalculateSpamCode(GetOTSKeys(privateKey, batchNo, 0).PublicKeyHash.Value);

	private uint CalculateSpamCode(ReadOnlySpan<byte> wotsKey0)
		=> EndianBitConverter.Little.ToUInt32(wotsKey0.Slice(^4));

	private OTSKeyPair GetOTSKeys(PrivateKey privateKey, ulong batchNo, int index) =>
		_ots.GenerateKeys(Tools.Array.Concat<byte>(EndianBitConverter.Little.GetBytes((uint)index), EndianBitConverter.Little.GetBytes((ulong)batchNo), privateKey.RawBytes));

	private (ulong batchNo, int otsIndex) GetOTSIndex(int height, ulong signerNonce) {
		var batchLength = 1U << height;
		return (signerNonce / batchLength, (int)(signerNonce % batchLength));
	}

	/// <summary>
	/// Tells whether the one-time scheme signs a message digest of <paramref name="length"/> bytes, every length when it signs the message
	/// itself, whose message digest has no fixed length, and otherwise only the length of its message digest.
	/// </summary>
	private bool IsMessageDigestLength(int length)
		=> _ots.Config.MessageDigestSize == 0 || length == _ots.Config.MessageDigestSize;

	private static IOTSAlgorithm InstantiateOTSAlgorithm(AMSOTS ots) {
		switch (ots) {
			case AMSOTS.WOTS:
				return new WOTS(WOTS.Configuration.Default.W, true);
			case AMSOTS.WOTS_Sharp:
				return new WOTSSharp(WOTSSharp.Configuration.Default.W, true);
			default:
				throw new NotSupportedException(ots.ToString());
		}
	}


	public abstract class Key : IKey {

		protected Key(byte[] immutableRawBytes, uint keyCode) {
			RawBytes = immutableRawBytes;
			KeyCode = keyCode;
		}

		public readonly byte[] RawBytes;

		/// <summary>
		/// The code of the private key, which a hash of its bytes under the scheme's hash function gives, and which its public keys carry.
		/// </summary>
		public readonly uint KeyCode;

		public override bool Equals(object obj) {
			if (obj is Key key) {
				return Equals(key);
			}
			return false;
		}

		/// <summary>
		/// Tells whether the other key has the same key code, so that keys of schemes with other hash functions differ, and the same bytes,
		/// compared in fixed time since a private key holds the secret.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		protected bool Equals(Key other)
			=> other is not null && other.KeyCode == KeyCode && Tools.Crypto.FixedTimeEquals(RawBytes, other.RawBytes);

		/// <summary>
		/// Returns the key code as the hash code, so that no hash code is computed from a private key's secret. A public key, which holds no
		/// secret, hashes its bytes instead.
		/// </summary>
		public override int GetHashCode() => unchecked((int)KeyCode);

		#region IKey

		byte[] IKey.RawBytes => RawBytes;

		#endregion

	}


	public class PrivateKey : Key, IPrivateKey {

		public readonly byte Version;
		public readonly byte Height;
		private readonly IDictionary<ulong, PublicKeyWithBatch> _derivedKeys;

		internal PrivateKey(byte[] immutableRawBytes, CHF chf)
			: base(immutableRawBytes, CalculateKeyCode(immutableRawBytes, chf)) {
			// Refuse bytes of another length or version
			Guard.Argument(immutableRawBytes.Length == PrivateKeyLength, nameof(immutableRawBytes), $"Private key must be {PrivateKeyLength} bytes");
			Version = immutableRawBytes[0];
			Guard.Argument(Version == AMS.Version, nameof(immutableRawBytes), "Unrecognized version");

			// Read the height from where key generation writes it
			Height = immutableRawBytes[PrivateKeyHeightOffset];
			Guard.Argument(Height <= MaxHeight, nameof(immutableRawBytes), "Unsupported key height");

			// Remember derived batches in a synchronized dictionary, since threads that sign with one key read and add batches together
			_derivedKeys = new SynchronizedDictionary<ulong, PublicKeyWithBatch>();
			DerivedKeys = _derivedKeys.AsReadOnly();
		}

		/// <summary>The public keys of the batches that this key has derived and remembered, by batch number.</summary>
		public IReadOnlyDictionary<ulong, PublicKeyWithBatch> DerivedKeys { get; }

		internal void RememberDerivedKey(PublicKeyWithBatch publicKey) => _derivedKeys[publicKey.BatchNo] = publicKey;

		/// <summary>
		/// Reads a private key from its bytes. Bytes of another length, of another version or with a height beyond
		/// <see cref="MaxHeight"/> are not a private key.
		/// </summary>
		public static bool TryParse(ReadOnlySpan<byte> rawBytes, CHF chf, out PrivateKey privateKey) {
			// Refuse bytes that are not a private key
			if (rawBytes.Length != PrivateKeyLength || rawBytes[0] != AMS.Version || rawBytes[PrivateKeyHeightOffset] > MaxHeight) {
				privateKey = null;
				return false;
			}

			// Copy the bytes, since the key keeps them
			privateKey = new PrivateKey(rawBytes.ToArray(), chf);
			return true;
		}

		private static uint CalculateKeyCode(ReadOnlySpan<byte> privateKeyRawBytes, CHF chf)
			=> EndianBitConverter.Little.ToUInt32(Hashers.Iterate(chf, privateKeyRawBytes, 2).AsSpan(^4));

	}


	public class PublicKey : Key, IPublicKey {
		public readonly ulong BatchNo;
		public readonly uint SpamCode;
		public readonly byte[] BatchRoot;

		internal PublicKey(byte[] immutableRawBytes)
			: base(immutableRawBytes, ExtractKeyCode(immutableRawBytes)) {
			BatchNo = ExtractBatchNo(immutableRawBytes);
			SpamCode = ExtractSpamCode(immutableRawBytes);
			BatchRoot = ExtractBatchRoot(immutableRawBytes).ToArray();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint ExtractKeyCode(ReadOnlySpan<byte> publicKeyRawBytes)
			=> EndianBitConverter.Little.ToUInt32(publicKeyRawBytes, 0);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ulong ExtractBatchNo(ReadOnlySpan<byte> publicKeyRawBytes)
			=> EndianBitConverter.Little.ToUInt64(publicKeyRawBytes, 4);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint ExtractSpamCode(ReadOnlySpan<byte> publicKeyRawBytes)
			=> EndianBitConverter.Little.ToUInt32(publicKeyRawBytes, 12);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ReadOnlySpan<byte> ExtractBatchRoot(ReadOnlySpan<byte> publicKeyRawBytes)
			=> publicKeyRawBytes.Slice(16);

		/// <summary>
		/// Returns a hash code of the key's bytes. Every public key of one private key carries its key code, so the key code alone would give
		/// them all one hash code.
		/// </summary>
		public override int GetHashCode() => ByteArrayEqualityComparer.Instance.GetHashCode(RawBytes);

		public static bool TryParse(ReadOnlySpan<byte> rawBytes, CHF chf, out PublicKey publicKey) {
			if (rawBytes.Length != Hashers.GetDigestSizeBytes(chf) + 16) {
				publicKey = null;
				return false;
			}
			publicKey = new PublicKey(rawBytes.ToArray());
			return true;
		}
	}


	public class PublicKeyWithBatch : PublicKey {
		public readonly IMerkleTree Batch;

		internal PublicKeyWithBatch(byte[] immutableRawBytes, IMerkleTree batch)
			: base(immutableRawBytes) {
			Batch = batch;
		}

	}


	public sealed class Configuration : ICloneable<Configuration> {
		public const int DefaultHeight = 8;
		public readonly int H;
		public readonly OTSConfig OTS;

		public Configuration(OTSConfig otsConfig) : this(otsConfig, 8) {
		}

		public Configuration(OTSConfig otsConfig, int h) {
			Guard.ArgumentInRange(h, 0, AMS.MaxHeight, nameof(h));
			OTS = (OTSConfig)otsConfig.Clone();
			H = h;
		}

		public Configuration Clone() => new Configuration(OTS, H);

	}

}

