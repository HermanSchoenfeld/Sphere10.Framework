// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// Reads the pixels of a signature's PNG file, as far as needed to tell a drawing from a blank or broken image, and writes the clean copy that
/// is kept. It reads the 8-bit, non-interlaced images a browser's canvas writes (grey, grey and alpha, palette, RGB and RGBA) of at most
/// <see cref="SignatureBox.MaxWidth"/> by <see cref="SignatureBox.MaxHeight"/> pixels, and nothing else. It works on the bytes of a file
/// that are already read, so a chunk can claim no more bytes than the file holds, and it never holds more than two rows of pixels, so the
/// pixels it inflates are bounded by the largest image it reads.
/// </summary>
internal static class SignatureImage {
	private static ReadOnlySpan<byte> Signature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

	/// <summary>
	/// The clean copy of a drawing: the PNG signature followed by the file's header, palette, transparency, image data and end chunks as they
	/// are, so that any other chunk and anything after the end is dropped. Null when the file is not a readable PNG image within the size
	/// read, or when its pixels are all the same, where every fully transparent pixel counts as the same.
	/// </summary>
	/// <param name="file">The whole file.</param>
	public static byte[] ReadDrawing(byte[] file) {
		try {
			return Read(file);
		} catch (Exception error) when (error is InvalidDataException or EndOfStreamException or IOException) {
			return null;
		}
	}

	private static byte[] Read(byte[] file) {
		// The file starts with the PNG signature and its header.
		if (file.Length < Signature.Length || !file.AsSpan(0, Signature.Length).SequenceEqual(Signature))
			return null;
		var offset = Signature.Length;
		var header = NextChunk(file, ref offset, out var type, out var headerStart);
		if (type != "IHDR" || header.Length != 13)
			return null;
		var width = BinaryPrimitives.ReadInt32BigEndian(header.Slice(0, 4));
		var height = BinaryPrimitives.ReadInt32BigEndian(header.Slice(4, 4));
		var (bitDepth, colourType, compression, filter, interlace) = (header[8], header[9], header[10], header[11], header[12]);
		var channels = colourType switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4, _ => 0 };
		if (width is < 1 or > SignatureBox.MaxWidth || height is < 1 or > SignatureBox.MaxHeight || bitDepth != 8 || channels == 0 || compression != 0 || filter != 0 || interlace != 0)
			return null;

		// The image data is the concatenation of its data chunks, up to the end chunk. The clean copy keeps the chunks that draw the image.
		using var clean = new MemoryStream();
		clean.Write(Signature);
		clean.Write(file, headerStart, offset - headerStart);
		using var compressed = new MemoryStream();
		while (true) {
			var data = NextChunk(file, ref offset, out type, out var start);
			if (type is "PLTE" or "tRNS" or "IDAT" or "IEND")
				clean.Write(file, start, offset - start);
			if (type == "IDAT")
				compressed.Write(data);
			else if (type == "IEND")
				break;
		}
		compressed.Position = 0;
		return HasTwoColours(compressed, width, height, channels, colourType) ? clean.ToArray() : null;
	}

	// Whether the pixels differ. Each row is a filter byte and the row's bytes, filtered against the row before, and the first pixel is the one
	// the others are compared with. No more than the image's own rows are inflated, whatever the compressed data holds.
	private static bool HasTwoColours(Stream compressed, int width, int height, int channels, byte colourType) {
		using var pixels = new ZLibStream(compressed, CompressionMode.Decompress);
		var stride = width * channels;
		var previous = new byte[stride];
		var row = new byte[stride];
		var first = new byte[channels];
		for (var y = 0; y < height; y++) {
			var filterType = pixels.ReadByte();
			if (filterType < 0)
				return false;
			pixels.ReadExactly(row);
			if (!Unfilter(filterType, row, previous, channels))
				return false;
			if (y == 0)
				Normalise(row.AsSpan(0, channels), colourType, first);
			for (var x = 0; x < stride; x += channels)
				if (!IsSame(row.AsSpan(x, channels), colourType, first))
					return true;
			(previous, row) = (row, previous);
		}
		return false;
	}

	// The data of the chunk at the offset, which moves past the chunk. A chunk that claims more bytes than the file holds is refused before
	// anything is read. The checksum is not checked, because the compressed data carries its own.
	private static ReadOnlySpan<byte> NextChunk(byte[] file, ref int offset, out string type, out int start) {
		start = offset;
		if (file.Length - offset < 12)
			throw new InvalidDataException("The image ends inside a chunk");
		var length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(offset, 4));
		if (length < 0 || length > file.Length - offset - 12)
			throw new InvalidDataException("A chunk of the image is longer than the file");
		type = System.Text.Encoding.ASCII.GetString(file, offset + 4, 4);
		var data = file.AsSpan(offset + 8, length);
		offset += 12 + length;
		return data;
	}

	// Undoes a row's filter in place, against the row above it.
	private static bool Unfilter(int filterType, byte[] row, byte[] previous, int channels) {
		if (filterType > 4)
			return false;
		for (var i = 0; i < row.Length; i++) {
			var left = i >= channels ? row[i - channels] : 0;
			var up = previous[i];
			var upLeft = i >= channels ? previous[i - channels] : 0;
			row[i] = filterType switch {
				1 => (byte)(row[i] + left),
				2 => (byte)(row[i] + up),
				3 => (byte)(row[i] + (left + up) / 2),
				4 => (byte)(row[i] + Paeth(left, up, upLeft)),
				_ => row[i]
			};
		}
		return true;
	}

	private static int Paeth(int left, int up, int upLeft) {
		var estimate = left + up - upLeft;
		var (toLeft, toUp, toUpLeft) = (Math.Abs(estimate - left), Math.Abs(estimate - up), Math.Abs(estimate - upLeft));
		return toLeft <= toUp && toLeft <= toUpLeft ? left : toUp <= toUpLeft ? up : upLeft;
	}

	// Whether a pixel is the same as the first: a fully transparent pixel is the same as another whatever its colour.
	private static bool IsSame(ReadOnlySpan<byte> pixel, byte colourType, ReadOnlySpan<byte> first)
		=> IsTransparent(pixel, colourType) ? IsTransparent(first, colourType) : pixel.SequenceEqual(first);

	// Copies a pixel as it is compared, with a fully transparent pixel as all zeros.
	private static void Normalise(ReadOnlySpan<byte> pixel, byte colourType, Span<byte> target) {
		if (IsTransparent(pixel, colourType))
			target.Clear();
		else
			pixel.CopyTo(target);
	}

	private static bool IsTransparent(ReadOnlySpan<byte> pixel, byte colourType)
		=> (colourType == 4 && pixel[1] == 0) || (colourType == 6 && pixel[3] == 0);
}
