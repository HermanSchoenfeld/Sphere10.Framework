// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework;

public class ItemSigner<TItem> : IItemSigner<TItem> {

	public ItemSigner(IItemSerializer<TItem> serializer, CHF chf, DSS dss, Endianness endianness = Endianness.LittleEndian)
		: this(new ItemDigestor<TItem>(chf, serializer, endianness), Signers.Create(dss)) {
	}

	public ItemSigner(IItemHasher<TItem> digestor, DSS dss)
		: this(digestor, Signers.Create(dss)) {
	}

	/// <summary>
	/// Creates an item signer that signs the digest of an item. A scheme whose message digest length is 0 salts the message itself, as
	/// W-OTS# and WAMS# do, and takes only a digestor of <see cref="CHF.ConcatBytes"/>, which gives the serialized item, since a hash of
	/// the item taken before the salt would carry its collisions into the signature.
	/// </summary>
	public ItemSigner(IItemHasher<TItem> digestor, IDigitalSignatureScheme digitalSignatureScheme) {
		// Refuse a digestor that hashes the item for a scheme that salts the message itself
		Guard.ArgumentNotNull(digestor, nameof(digestor));
		Guard.ArgumentNotNull(digitalSignatureScheme, nameof(digitalSignatureScheme));
		Guard.Argument(digitalSignatureScheme.MessageDigestLength > 0 || digestor.DigestLength == 0, nameof(digestor),
			"A scheme that salts the message itself signs the serialized item, so its digestor must use CHF.ConcatBytes");

		// Keep the digestor and the scheme
		Digestor = digestor;
		DigitalSignatureScheme = digitalSignatureScheme;
	}

	public IItemHasher<TItem> Digestor { get; }

	public IDigitalSignatureScheme DigitalSignatureScheme { get; }

	public bool TrySign(TItem item, IPrivateKey privateKey, ulong signerNonce, out byte[] signature) {
		var digest = Digestor.Hash(item);
		signature = DigitalSignatureScheme.SignDigest(privateKey, digest, signerNonce);
		return true;
	}

	public bool TryVerify(TItem item, IPublicKey publicKey, byte[] signature, out bool isValidSignature) {
		var digest = Digestor.Hash(item);
		isValidSignature = DigitalSignatureScheme.VerifyDigest(signature, digest, publicKey);
		return true;
	}
}

