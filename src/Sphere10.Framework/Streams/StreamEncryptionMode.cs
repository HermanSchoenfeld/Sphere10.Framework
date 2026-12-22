// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework;

/// <summary>
/// How an <see cref="EncryptedStream{TStream}"/> encrypts, which decides whether its bytes may be rewritten in place. Both modes keep
/// the stream's length and offsets, and neither detects tampering, so authenticate the ciphertext separately where that matters.
/// </summary>
public enum StreamEncryptionMode {

	/// <summary>
	/// AES-XTS (IEEE 1619), the mode of disk encryption, and the default. Bytes may be rewritten in place any number of times: someone
	/// holding an old and a new copy learns which 16-byte blocks changed, never what they hold. Use it for storage that is updated,
	/// such as transactional collections and object spaces. The key is 32 or 64 bytes (AES-128 or AES-256), and the backing stream
	/// must be readable and seekable.
	/// </summary>
	XTS = 0,

	/// <summary>
	/// AES-CTR, for a stream written once under a fresh initialization vector. Rewriting a byte in place exposes its contents to
	/// someone holding both copies, so never use it for storage that is updated. It suits one-shot messages, such as each item of
	/// <see cref="Encrypted{TObject}"/> and <see cref="ItemSealer{TItem}"/>, and works over streams that cannot seek.
	/// </summary>
	CTR = 1,
}
