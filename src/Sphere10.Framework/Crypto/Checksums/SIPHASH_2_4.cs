// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Buffers.Binary;
using System.Numerics;

namespace Sphere10.Framework;

/// <summary>
/// SipHash-2-4, a fast keyed hash of short inputs. A hash table that hashes its keys under a secret random key resists inputs chosen to share a hash, which an
/// unkeyed hash such as <see cref="MURMUR3_32"/> does not.
/// </summary>
/// <remarks>See https://www.aumasson.jp/siphash/siphash.pdf for the algorithm and its reference outputs.</remarks>
public static class SIPHASH_2_4 {
	/// <summary>The size of a key in bytes.</summary>
	public const int KeySize = 16;

	/// <summary>Hashes <paramref name="buffer"/> under <paramref name="key"/>, which is <see cref="KeySize"/> bytes, to the 64-bit SipHash-2-4 output.</summary>
	public static ulong Execute(ReadOnlySpan<byte> key, ReadOnlySpan<byte> buffer) {
		// The state starts from the key's two halves and the algorithm's constants
		Guard.Argument(key.Length == KeySize, nameof(key), $"A key is {KeySize} bytes");
		var k0 = BinaryPrimitives.ReadUInt64LittleEndian(key);
		var k1 = BinaryPrimitives.ReadUInt64LittleEndian(key[8..]);
		var v0 = k0 ^ 0x736f6d6570736575UL;
		var v1 = k1 ^ 0x646f72616e646f6dUL;
		var v2 = k0 ^ 0x6c7967656e657261UL;
		var v3 = k1 ^ 0x7465646279746573UL;

		// Each whole block of eight bytes is compressed with two rounds
		var wholeBlocksLength = buffer.Length & ~7;
		for (var offset = 0; offset < wholeBlocksLength; offset += 8) {
			var block = BinaryPrimitives.ReadUInt64LittleEndian(buffer[offset..]);
			v3 ^= block;
			Round(ref v0, ref v1, ref v2, ref v3);
			Round(ref v0, ref v1, ref v2, ref v3);
			v0 ^= block;
		}

		// The last block holds the remaining bytes with the input's length in its top byte
		var lastBlock = (ulong)buffer.Length << 56;
		var remainder = buffer[wholeBlocksLength..];
		for (var i = 0; i < remainder.Length; i++)
			lastBlock |= (ulong)remainder[i] << (8 * i);
		v3 ^= lastBlock;
		Round(ref v0, ref v1, ref v2, ref v3);
		Round(ref v0, ref v1, ref v2, ref v3);
		v0 ^= lastBlock;

		// Four finalization rounds mix the state into the output
		v2 ^= 0xff;
		Round(ref v0, ref v1, ref v2, ref v3);
		Round(ref v0, ref v1, ref v2, ref v3);
		Round(ref v0, ref v1, ref v2, ref v3);
		Round(ref v0, ref v1, ref v2, ref v3);
		return v0 ^ v1 ^ v2 ^ v3;
	}

	// One SipRound of additions, rotations and exclusive ors over the state
	private static void Round(ref ulong v0, ref ulong v1, ref ulong v2, ref ulong v3) {
		// The two halves of the state mix, then mix across
		unchecked {
			v0 += v1;
			v1 = BitOperations.RotateLeft(v1, 13);
			v1 ^= v0;
			v0 = BitOperations.RotateLeft(v0, 32);
			v2 += v3;
			v3 = BitOperations.RotateLeft(v3, 16);
			v3 ^= v2;
			v0 += v3;
			v3 = BitOperations.RotateLeft(v3, 21);
			v3 ^= v0;
			v2 += v1;
			v1 = BitOperations.RotateLeft(v1, 17);
			v1 ^= v2;
			v2 = BitOperations.RotateLeft(v2, 32);
		}
	}
}
