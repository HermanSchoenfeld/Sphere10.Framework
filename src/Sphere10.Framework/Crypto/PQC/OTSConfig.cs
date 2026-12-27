// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework;

public abstract class OTSConfig : ICloneable {
	public readonly AMSOTS AMSID;
	public readonly CHF HashFunction;

	/// <summary>The hash function of a message, whose digest the scheme signs.</summary>
	public readonly CHF MessageDigestHashFunction;

	public readonly bool UsePublicKeyHashOptimization;
	public readonly int DigestSize;

	/// <summary>The length in bytes of the message digest that the scheme signs, the length of a digest of <see cref="MessageDigestHashFunction"/>.</summary>
	public readonly int MessageDigestSize;

	public readonly OTSKeySize KeySize;
	public readonly OTSKeySize PublicKeySize;
	public readonly OTSKeySize SignatureSize;

	protected OTSConfig(AMSOTS id, CHF chf, CHF messageDigestCHF, int digestSize, bool publicKeyIsHashed, OTSKeySize keySize, OTSKeySize publicKeySize,
		OTSKeySize signatureSize) {
		AMSID = id;
		HashFunction = chf;
		MessageDigestHashFunction = messageDigestCHF;
		DigestSize = digestSize;
		MessageDigestSize = Hashers.GetDigestSizeBytes(messageDigestCHF);
		UsePublicKeyHashOptimization = publicKeyIsHashed;
		KeySize = keySize;
		PublicKeySize = publicKeySize;
		SignatureSize = signatureSize;
	}

	public abstract object Clone();
}

