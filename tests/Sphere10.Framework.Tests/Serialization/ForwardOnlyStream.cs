// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;

namespace Sphere10.Framework.Tests;

/// <summary>
/// A stream over bytes in memory that cannot seek or tell its length, and that gives at most a few bytes to each read, as a network stream does.
/// </summary>
internal sealed class ForwardOnlyStream : MemoryStream {
	// The most bytes that one read gives
	private const int ReadStep = 4096;

	/// <summary>Creates a stream that reads <paramref name="data"/> from its start.</summary>
	public ForwardOnlyStream(byte[] data)
		: base(data) {
	}

	/// <inheritdoc />
	public override bool CanSeek => false;

	/// <inheritdoc />
	public override long Length => throw new NotSupportedException();

	/// <inheritdoc />
	public override int Read(Span<byte> buffer) => base.Read(buffer[..Math.Min(ReadStep, buffer.Length)]);

	/// <inheritdoc />
	public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(ReadStep, count));
}
