// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework;

/// <summary>
/// Decorates a signature scheme to sign the inner scheme's message digest of a fresh salt followed by the message, appending the salt to
/// the signature. Since the salt precedes the whole message in the hash, a collision of message digests found ahead of time does not carry
/// a signature to another message. The message digest of this scheme is therefore the message itself, of any length, which signing salts.
/// </summary>
public class SaltedSignatureScheme<TPrivateKey, TPublicKey, TScheme> : DigitalSignatureSchemeDecorator<TPrivateKey, TPublicKey, TScheme>
	where TPrivateKey : IPrivateKey
	where TPublicKey : IPublicKey
	where TScheme : IDigitalSignatureScheme {
	private readonly int _saltSizeBytes;

	public SaltedSignatureScheme(CHF saltingCHF, int saltSizeBytes, TScheme internalScheme)
		: base(internalScheme) {
		SaltingCHF = saltingCHF;
		_saltSizeBytes = saltSizeBytes;
	}

	/// <summary>
	/// The hash function given at construction. Signing hashes the salted message with the inner scheme's own message digest, so this
	/// scheme no longer hashes with it.
	/// </summary>
	public CHF SaltingCHF { get; }

	public override DigitalSignatureSchemeTraits Traits => Internal.Traits | DigitalSignatureSchemeTraits.Salted;

	/// <summary>The length of the message digest, 0 since the message digest is the message itself, of any length.</summary>
	public override int MessageDigestLength => 0;

	public virtual byte[] GenerateSalt(ReadOnlySpan<byte> message)
		=> Tools.Crypto.GenerateCryptographicallyRandomBytes(_saltSizeBytes);

	public virtual byte[] JoinSalt(ReadOnlySpan<byte> other, ReadOnlySpan<byte> salt)
		=> Tools.Array.Concat(other, salt);

	public virtual void SplitSalt(ReadOnlySpan<byte> saltedSignature, out ReadOnlySpan<byte> other, out ReadOnlySpan<byte> salt) {
		other = saltedSignature.Slice(0, saltedSignature.Length - _saltSizeBytes);
		salt = saltedSignature.Slice(^_saltSizeBytes);
	}

	/// <summary>
	/// Gives the message itself, which <see cref="SignDigest"/> salts before the inner scheme digests it, so that the salt precedes the
	/// whole message in the hash.
	/// </summary>
	public override byte[] CalculateMessageDigest(ReadOnlySpan<byte> message)
		=> message.ToArray();

	/// <summary>
	/// Signs a message, the message digest of this scheme, with a fresh salt. The inner scheme signs its own message digest of the salt
	/// followed by the message, and the salt is appended to its signature.
	/// </summary>
	public override byte[] SignDigest(IPrivateKey privateKey, ReadOnlySpan<byte> messageDigest, ulong signerNonce) {
		// Draw a salt, then have the inner scheme sign its digest of the salt followed by the message and append the salt
		Guard.ArgumentNotNull(privateKey, nameof(privateKey));
		var salt = GenerateSalt(messageDigest);
		var signature = Internal.SignDigest(privateKey, Internal.CalculateMessageDigest(Tools.Array.Concat<byte>(salt, messageDigest)), signerNonce);
		return JoinSalt(signature, salt);
	}

	/// <summary>
	/// Verifies a salted signature of a message, the message digest of this scheme, as the inner scheme's signature of its own message
	/// digest of the salt that the signature carries followed by the message.
	/// </summary>
	public override bool VerifyDigest(ReadOnlySpan<byte> saltedSignature, ReadOnlySpan<byte> messageDigest, ReadOnlySpan<byte> publicKey) {
		// Split the salt off the signature, then verify the inner signature of the inner digest of the salt followed by the message
		SplitSalt(saltedSignature, out var signature, out var salt);
		return Internal.VerifyDigest(signature, Internal.CalculateMessageDigest(Tools.Array.Concat(salt, messageDigest)), publicKey);
	}

}

