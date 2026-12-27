// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Text;

namespace Sphere10.Framework;

public class StringSerializer : ItemSerializerBase<string> {
	// The longest string in bytes whose buffer is taken from the stack
	private const int MaximumStackByteCount = 512;

	private readonly SizeDescriptorSerializer _sizeSerializer;

	public StringSerializer()
		: this(Encoding.UTF8) {
	}

	public StringSerializer(Encoding textEncoding, SizeDescriptorStrategy sizeDescriptorStrategy = SizeDescriptorStrategy.UseCVarInt)
		: this(textEncoding, sizeDescriptorStrategy, int.MaxValue) {
	}

	public StringSerializer(Encoding textEncoding, int maximumByteCount)
		: this(textEncoding, SizeDescriptorStrategy.UseCVarInt, maximumByteCount) {
	}

	/// <summary>Retains the existing wire format while bounding encoded and declared payload bytes before allocation.</summary>
	public StringSerializer(Encoding textEncoding, SizeDescriptorStrategy sizeDescriptorStrategy, int maximumByteCount) {
		Guard.ArgumentNotNull(textEncoding, nameof(textEncoding));
		Guard.ArgumentGTE(maximumByteCount, 0, nameof(maximumByteCount));
		TextEncoding = textEncoding;
		MaximumByteCount = maximumByteCount;
		_sizeSerializer = new SizeDescriptorSerializer(sizeDescriptorStrategy);
	}

	public static StringSerializer UTF8 { get; } = new(Encoding.UTF8);

	public static StringSerializer ASCII { get; } = new(Encoding.ASCII);

	[Obsolete("UTF-7 is insecure. Use UTF8 for new data; retained for legacy serialization compatibility.", DiagnosticId = "SYSLIB0001")]
	public static StringSerializer UTF7 { get; } = new(Encoding.UTF7);

	public static StringSerializer Unicode { get; } = new(Encoding.Unicode);

	public static StringSerializer BigEndianUnicode { get; } = new(Encoding.BigEndianUnicode);

	public static StringSerializer Default { get; } = new(Encoding.Default);

	public static StringSerializer UTF32 { get; } = new(Encoding.UTF32);


	public Encoding TextEncoding { get; }
	public int MaximumByteCount { get; }

	/// <summary>The bytes that an empty string takes, which are those of its length.</summary>
	internal override long MinimumSize => _sizeSerializer.MinimumSize;

	public override long CalculateSize(SerializationContext context, string item) {
		var textByteCount = TextEncoding.GetByteCount(item);
		Guard.Ensure(textByteCount <= MaximumByteCount, $"The encoded string exceeds its configured byte limit ({MaximumByteCount}).");
		var sizeCount = _sizeSerializer.CalculateSize(context, textByteCount);
		return sizeCount + textByteCount;
	}

	public override void Serialize(string item, EndianBinaryWriter writer, SerializationContext context) {
		var byteCount = TextEncoding.GetByteCount(item);
		Guard.Ensure(byteCount <= MaximumByteCount, $"The encoded string exceeds its configured byte limit ({MaximumByteCount}).");
		_sizeSerializer.Serialize(byteCount, writer, context);
		using BorrowArrayScope<byte>? rented = byteCount <= MaximumStackByteCount ? null : Tools.Scope.EnterBorrowArrayScope(byteCount);
		Span<byte> bytes = rented.HasValue ? rented.Value.Span : stackalloc byte[byteCount];
		bytes.Clear();
		TextEncoding.GetBytes(item.AsSpan(), bytes);
		writer.Write(bytes);
	}

	/// <summary>
	/// Reads a string. The length is trusted only as far as the stream holds that many bytes: a length beyond them is refused before a buffer of that
	/// length is taken, so a damaged or hostile stream cannot make a reader reserve memory.
	/// </summary>
	/// <exception cref="InvalidDataException">The stream holds fewer bytes than the length it announces, or announces a length no array can have.</exception>
	public override string Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// The length is whatever the stream announces, so a stream that knows its length is asked at once whether the bytes are there
		var byteCount = _sizeSerializer.DeserializeLength(reader, context);
		Guard.Ensure(byteCount <= MaximumByteCount, $"The declared string exceeds its configured byte limit ({MaximumByteCount}).");
		var knowsLength = reader.TryGetBytesLeft(out var bytesLeft);
		if (knowsLength && byteCount > bytesLeft)
			throw new InvalidDataException($"The stream announces a string of {byteCount} bytes and holds {bytesLeft}");

		// A stream that cannot tell its length vouches for no buffer, so the reader reserves the bytes of a long string in steps as they arrive
		if (!knowsLength && byteCount > MaximumStackByteCount) {
			var arrived = reader.ReadBytes(byteCount);
			if (arrived.Length != byteCount)
				throw new InvalidDataException($"The stream announces a string of {byteCount} bytes and ended after {arrived.Length}");
			return TextEncoding.GetString(arrived.AsSpan());
		}

		// The bytes are there, or few enough for the stack, so they are read into one buffer
		using BorrowArrayScope<byte>? rented = byteCount <= MaximumStackByteCount ? null : Tools.Scope.EnterBorrowArrayScope(byteCount);
		Span<byte> bytes = rented.HasValue ? rented.Value.Span : stackalloc byte[byteCount];
		var read = reader.ReadBytes(bytes);
		if (read != byteCount)
			throw new InvalidDataException($"The stream announces a string of {byteCount} bytes and ended after {read}");
		return TextEncoding.GetString(bytes);
	}
}

