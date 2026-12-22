// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Sphere10.Framework;

public static class SpanExtensions {

	/// <summary>Combines every byte of <paramref name="destination"/> with the byte at the same index of <paramref name="source"/> by exclusive or.</summary>
	/// <param name="destination">The bytes changed in place.</param>
	/// <param name="source">The bytes combined in, at least as many as <paramref name="destination"/> has.</param>
	public static void XorWith(this Span<byte> destination, ReadOnlySpan<byte> source) {
		// Whole machine words go first and the remaining bytes one at a time
		Guard.Argument(source.Length >= destination.Length, nameof(source), "The source is shorter than the destination.");
		var words = MemoryMarshal.Cast<byte, ulong>(destination);
		var sourceWords = MemoryMarshal.Cast<byte, ulong>(source[..destination.Length]);
		for (var index = 0; index < words.Length; index++)
			words[index] ^= sourceWords[index];
		for (var index = words.Length * sizeof(ulong); index < destination.Length; index++)
			destination[index] ^= source[index];
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ReadOnlySpan<T> Slice<T>(this ReadOnlySpan<T> span, Index index)
		=> span.Slice(index.GetOffset(span.Length));

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ReadOnlySpan<T> Slice<T>(this ReadOnlySpan<T> span, Range range) {
		var (offset, length) = range.GetOffsetAndLength(span.Length);
		return span.Slice(offset, length);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Span<T> Slice<T>(this Span<T> span, Index index)
		=> span.Slice(index.GetOffset(span.Length));

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Span<T> Slice<T>(this Span<T> span, Range range) {
		var (offset, length) = range.GetOffsetAndLength(span.Length);
		return span.Slice(offset, length);
	}
}

