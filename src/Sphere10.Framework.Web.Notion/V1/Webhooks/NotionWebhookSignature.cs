// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Security.Cryptography;
using System.Text;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Verifies and creates the signature Notion sends with a webhook in the <c>X-Notion-Signature</c> header. The signature is
/// <c>sha256=</c> followed by the HMAC-SHA256 of the request body, keyed with the webhook's verification token, as 64 hex characters.
/// </summary>
public static class NotionWebhookSignature {

	private const string SignaturePrefix = "sha256=";

	/// <summary>Says whether a signature is the one Notion makes for a request body. Missing or malformed input is never valid and never throws.</summary>
	/// <param name="body">The request body as text, read as UTF-8.</param>
	/// <param name="signature">The value of the <c>X-Notion-Signature</c> header.</param>
	/// <param name="verificationToken">The verification token of the webhook.</param>
	public static bool VerifySignature(string body, string signature, string verificationToken)
		=> body != null && VerifySignature(Encoding.UTF8.GetBytes(body), signature, verificationToken);

	/// <summary>Says whether a signature is the one Notion makes for a request body. Missing or malformed input is never valid and never throws.</summary>
	/// <param name="body">The request body exactly as received.</param>
	/// <param name="signature">The value of the <c>X-Notion-Signature</c> header.</param>
	/// <param name="verificationToken">The verification token of the webhook.</param>
	public static bool VerifySignature(byte[] body, string signature, string verificationToken) {
		// Anything missing, or a signature of another scheme, cannot be valid.
		if (body == null || string.IsNullOrEmpty(signature) || string.IsNullOrEmpty(verificationToken)
			|| !signature.StartsWith(SignaturePrefix, StringComparison.Ordinal))
			return false;

		// A SHA-256 digest is 32 bytes. The comparison takes the same time wherever the two digests differ.
		return HexEncoding.TryDecode(signature.Substring(SignaturePrefix.Length), out var provided, false)
			&& provided.Length == HMACSHA256.HashSizeInBytes
			&& CryptographicOperations.FixedTimeEquals(provided, HMACSHA256.HashData(Encoding.UTF8.GetBytes(verificationToken), body));
	}

	/// <summary>Creates the signature Notion would send for a request body, which lets a webhook handler be tested without Notion.</summary>
	/// <param name="body">The request body as text, signed as UTF-8.</param>
	/// <param name="verificationToken">The verification token of the webhook.</param>
	public static string SignPayload(string body, string verificationToken) {
		// The text is signed as the bytes Notion would send.
		Guard.ArgumentNotNull(body, nameof(body));
		return SignPayload(Encoding.UTF8.GetBytes(body), verificationToken);
	}

	/// <summary>Creates the signature Notion would send for a request body, which lets a webhook handler be tested without Notion.</summary>
	/// <param name="body">The request body.</param>
	/// <param name="verificationToken">The verification token of the webhook.</param>
	public static string SignPayload(byte[] body, string verificationToken) {
		// Notion writes the digest in lower-case hex.
		Guard.ArgumentNotNull(body, nameof(body));
		Guard.ArgumentNotNullOrEmpty(verificationToken, nameof(verificationToken));
		return SignaturePrefix + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(verificationToken), body)).ToLowerInvariant();
	}
}
