// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Numerics;
using System.Text;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// A 160-bit Kademlia identifier, which names nodes and keys alike and measures their closeness by the XOR of two identifiers.
/// </summary>
/// <remarks>
/// <para>The identifier is an unsigned 160-bit integer held as big-endian bytes, so bit 0 is the most significant bit of byte 0. Identifiers compare as
/// integers, which makes comparing two distances from <see cref="DistanceTo"/> compare closeness.</para>
/// <para><see cref="Random"/> draws an identifier from the cryptographic random generator, and <see cref="FromKey(byte[])"/> derives the identifier of a
/// key from its SHA-1 digest, as the Kademlia paper does. The default value is the zero identifier.</para>
/// </remarks>
public readonly struct KademliaID : IEquatable<KademliaID>, IComparable<KademliaID> {
	/// <summary>The bits of an identifier.</summary>
	public const int BitLength = 160;

	/// <summary>The bytes of an identifier.</summary>
	public const int ByteLength = BitLength / 8;

	private readonly ulong _high;
	private readonly ulong _middle;
	private readonly uint _low;

	/// <summary>Creates an identifier from its 20 big-endian bytes.</summary>
	public KademliaID(ReadOnlySpan<byte> bytes) {
		// The bytes hold the three parts, the most significant first
		Guard.Argument(bytes.Length == ByteLength, nameof(bytes), $"A Kademlia ID is {ByteLength} bytes long, not {bytes.Length}");
		_high = EndianBitConverter.Big.ToUInt64(bytes, 0);
		_middle = EndianBitConverter.Big.ToUInt64(bytes, 8);
		_low = EndianBitConverter.Big.ToUInt32(bytes, 16);
	}

	/// <summary>Creates an identifier from its most significant 64 bits, its middle 64 bits and its least significant 32 bits.</summary>
	private KademliaID(ulong high, ulong middle, uint low) {
		// The parts are taken as given
		_high = high;
		_middle = middle;
		_low = low;
	}

	/// <summary>The largest identifier, all of whose bits are set.</summary>
	public static KademliaID Max => new(ulong.MaxValue, ulong.MaxValue, uint.MaxValue);

	/// <summary>Draws an identifier from the cryptographic random generator.</summary>
	public static KademliaID Random() => new(Tools.Crypto.GenerateCryptographicallyRandomBytes(ByteLength));

	/// <summary>Derives the identifier of a key from its SHA-1 digest.</summary>
	public static KademliaID FromKey(byte[] key) {
		// The digest is exactly an identifier long
		Guard.ArgumentNotNull(key, nameof(key));
		return new KademliaID(Hashers.Hash(CHF.SHA1_160, key));
	}

	/// <summary>Derives the identifier of a text key from the SHA-1 digest of its UTF-8 bytes.</summary>
	public static KademliaID FromKey(string key) {
		// Text keys hash as UTF-8
		Guard.ArgumentNotNull(key, nameof(key));
		return FromKey(Encoding.UTF8.GetBytes(key));
	}

	/// <summary>The identifier of an integer from 0 to 2^160 - 1, such as <c>BigInteger.One &lt;&lt; 159</c> for the identifier whose only set bit is bit 0.</summary>
	public static KademliaID FromBigInteger(BigInteger value) {
		// The integer's big-endian bytes sit right-aligned in the identifier's 20 bytes
		Guard.Argument(value.Sign >= 0 && value.GetByteCount(isUnsigned: true) <= ByteLength, nameof(value), "A Kademlia ID is an integer from 0 to 2^160 - 1");
		var integerBytes = value.ToByteArray(isUnsigned: true, isBigEndian: true);
		var bytes = new byte[ByteLength];
		integerBytes.CopyTo(bytes, ByteLength - integerBytes.Length);
		return new KademliaID(bytes);
	}

	/// <summary>Reads an identifier from its 40 hexadecimal digits, with or without a 0x prefix.</summary>
	public static KademliaID Parse(string hex) {
		// The digits decode to the 20 bytes
		Guard.ArgumentNotNull(hex, nameof(hex));
		return new KademliaID(HexEncoding.Decode(hex));
	}

	/// <summary>The XOR distance between this identifier and <paramref name="other"/>.</summary>
	public KademliaID DistanceTo(KademliaID other) => this ^ other;

	/// <summary>The number of leading bits this identifier shares with <paramref name="other"/>, from 0 to 160.</summary>
	public int SharedPrefixLength(KademliaID other) {
		// The first differing bit ends the shared prefix
		var distance = this ^ other;
		if (distance._high != 0)
			return BitOperations.LeadingZeroCount(distance._high);
		if (distance._middle != 0)
			return 64 + BitOperations.LeadingZeroCount(distance._middle);
		if (distance._low != 0)
			return 128 + BitOperations.LeadingZeroCount(distance._low);
		return BitLength;
	}

	/// <summary>A random identifier whose first <paramref name="prefixLength"/> bits are those of this identifier.</summary>
	public KademliaID RandomWithPrefix(int prefixLength) {
		// The prefix comes from this identifier and every later bit from a random one
		Guard.ArgumentInRange(prefixLength, 0, BitLength, nameof(prefixLength));
		var random = Random();
		var highMask = prefixLength >= 64 ? ulong.MaxValue : prefixLength <= 0 ? 0UL : ulong.MaxValue << (64 - prefixLength);
		var middleMask = prefixLength >= 128 ? ulong.MaxValue : prefixLength <= 64 ? 0UL : ulong.MaxValue << (128 - prefixLength);
		var lowMask = prefixLength >= 160 ? uint.MaxValue : prefixLength <= 128 ? 0U : uint.MaxValue << (160 - prefixLength);
		return new KademliaID(
			(_high & highMask) | (random._high & ~highMask),
			(_middle & middleMask) | (random._middle & ~middleMask),
			(_low & lowMask) | (random._low & ~lowMask)
		);
	}

	/// <summary>This identifier with bit <paramref name="index"/> set, counted from the most significant bit 0.</summary>
	public KademliaID WithBitSet(int index) {
		// The bit falls in one of the three parts
		Guard.ArgumentInRange(index, 0, BitLength - 1, nameof(index));
		return index switch {
			< 64 => new KademliaID(_high | (1UL << (63 - index)), _middle, _low),
			< 128 => new KademliaID(_high, _middle | (1UL << (127 - index)), _low),
			_ => new KademliaID(_high, _middle, _low | (1U << (159 - index)))
		};
	}

	/// <summary>The identifier's 20 big-endian bytes.</summary>
	public byte[] ToByteArray() {
		// The parts are written most significant first
		var bytes = new byte[ByteLength];
		EndianBitConverter.Big.WriteTo(_high, bytes, 0);
		EndianBitConverter.Big.WriteTo(_middle, bytes, 8);
		EndianBitConverter.Big.WriteTo(_low, bytes, 16);
		return bytes;
	}

	/// <summary>The identifier as an unsigned integer.</summary>
	public BigInteger ToBigInteger() => new(ToByteArray(), isUnsigned: true, isBigEndian: true);

	/// <summary>Whether both identifiers have the same bits.</summary>
	public bool Equals(KademliaID other) => _high == other._high && _middle == other._middle && _low == other._low;

	/// <summary>Whether <paramref name="obj"/> is an identifier with the same bits.</summary>
	public override bool Equals(object obj) => obj is KademliaID other && Equals(other);

	/// <summary>Combines the identifier's bits.</summary>
	public override int GetHashCode() => HashCode.Combine(_high, _middle, _low);

	/// <summary>Compares the identifiers as unsigned integers.</summary>
	public int CompareTo(KademliaID other) {
		// The most significant differing part decides
		if (_high != other._high)
			return _high.CompareTo(other._high);
		if (_middle != other._middle)
			return _middle.CompareTo(other._middle);
		return _low.CompareTo(other._low);
	}

	/// <summary>The identifier's 40 hexadecimal digits.</summary>
	public override string ToString() => ToByteArray().ToHexString(true);

	/// <summary>Whether both identifiers have the same bits.</summary>
	public static bool operator ==(KademliaID left, KademliaID right) => left.Equals(right);

	/// <summary>Whether the identifiers differ.</summary>
	public static bool operator !=(KademliaID left, KademliaID right) => !left.Equals(right);

	/// <summary>Whether <paramref name="left"/> is the smaller integer.</summary>
	public static bool operator <(KademliaID left, KademliaID right) => left.CompareTo(right) < 0;

	/// <summary>Whether <paramref name="left"/> is the larger integer.</summary>
	public static bool operator >(KademliaID left, KademliaID right) => left.CompareTo(right) > 0;

	/// <summary>Whether <paramref name="left"/> is the smaller integer or equal.</summary>
	public static bool operator <=(KademliaID left, KademliaID right) => left.CompareTo(right) <= 0;

	/// <summary>Whether <paramref name="left"/> is the larger integer or equal.</summary>
	public static bool operator >=(KademliaID left, KademliaID right) => left.CompareTo(right) >= 0;

	/// <summary>The bitwise XOR of the identifiers, which is their Kademlia distance.</summary>
	public static KademliaID operator ^(KademliaID left, KademliaID right) => new(left._high ^ right._high, left._middle ^ right._middle, left._low ^ right._low);
}
