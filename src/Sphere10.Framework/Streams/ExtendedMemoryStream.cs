// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>
/// A stream that writes to an underlying <see cref="IBuffer"/> rather than a byte array (as <see cref="MemoryStream"/> does).
/// The purpose of this class is to provide a Stream similar in principle to a  <see cref="MemoryStream"/> but whose underlying streams of bytes
/// is decoupled from "contiguous block of memory". Example use cases include the ability to construct an arbitrarily large memory stream (by passing in an <see cref="MemoryPagedBuffer"/>) whose
/// contents are file-swapped automatically. The ability to construct a logical memory stream from a multitude of byte-fragments (via <see cref="FragmentedStream"/>).
/// </summary>
/// <remarks><see cref="ExtendedMemoryStream"/>'s are used extensively throughout the Sphere10.Framework Framework in particular as an internal mechanism to facilitate
/// memory paged, clustered, stream mapped and merkleized collections.
/// Array and single-byte operations delegate to the corresponding virtual span overload.
/// </remarks>
public class ExtendedMemoryStream : Stream, ILoadable {
	public event EventHandlerEx<object> Loading;
	public event EventHandlerEx<object> Loaded;

	// Appended by SetLength growth and never written to.
	private static readonly byte[] ZeroBlock = new byte[64 * 1024];
	private long _position;
	private readonly bool _disposeSource;
	private readonly IBuffer _source;

	public ExtendedMemoryStream()
		: this(new MemoryBuffer()) {
	}

	public ExtendedMemoryStream(IBuffer source, bool disposeSource = false) {
		Guard.ArgumentNotNull(source, nameof(source));
		_source = source;
		_position = 0;
		_disposeSource = disposeSource;
	}

	public bool RequiresLoad => _source is ILoadable { RequiresLoad: true };

	public void Load() {
		if (_source is ILoadable { RequiresLoad: true } loadable) {
			Loading?.Invoke(this);
			loadable.Load();
			Loaded?.Invoke(this);
		}
	}

	public async Task LoadAsync(CancellationToken cancellationToken = default) {
		if (_source is ILoadable { RequiresLoad: true } loadable) {
			Loading?.Invoke(this);
			await loadable.LoadAsync(cancellationToken);
			Loaded?.Invoke(this);
		}
	}

	public override bool CanRead => true;

	public override bool CanSeek => true;

	public override bool CanWrite => true;

	public override void Flush() {
		if (_source is IMemoryPagedList<byte> memPagedList) // TODO: add Flushable abstraction?
			memPagedList.Flush();
	}

	public override long Length => RequiresLoad ? throw new InvalidOperationException("Stream is not loaded") : _source.Count;

	public override long Position {
		get => _position;
		set {
			Guard.ArgumentInRange(value, 0, Length, "Value");
			_position = value;
		}
	}

	public override int Read(byte[] buffer, int offset, int count) {
		Guard.ArgumentNotNull(buffer, nameof(buffer));
		Guard.ArgumentInRange(offset, 0, buffer.Length - 1, nameof(offset));
		Guard.ArgumentInRange(count, 0, int.MaxValue, nameof(count));

		var remainingBufferBytes = buffer.Length - offset;
		return Read(buffer.AsSpan(offset, Math.Min(count, remainingBufferBytes)));
	}

	public override int Read(Span<byte> buffer) {
		if (Length == 0)
			return 0;
		var bytesRead = (int)Math.Max(0, Math.Min(buffer.Length, Length - Position));
		_source.ReadRange(Position, buffer[..bytesRead]);
		Position += bytesRead;
		Debug.Assert(0 <= Position && Position <= Length);
		return bytesRead;
	}

	public override int ReadByte() {
		Span<byte> buffer = stackalloc byte[1];
		return Read(buffer) == 0 ? -1 : buffer[0];
	}

	/// <summary>
	/// Set up the stream position
	/// </summary>
	/// <param name="offset">Position</param>
	/// <param name="origin">Position origin</param>
	/// <returns>Position after setup</returns>
	public override long Seek(long offset, SeekOrigin origin) {
		switch (origin) {
			case (SeekOrigin.Begin):
				Guard.ArgumentInRange(offset, 0, Math.Max(0, Length), nameof(offset));
				Position = offset;
				break;

			case (SeekOrigin.Current):
				Guard.ArgumentInRange(offset, -Position, Math.Max(0, Length - Position), nameof(offset));
				Position = Position + offset;
				break;

			case (SeekOrigin.End):
				Guard.ArgumentInRange(offset, -Length, 0, nameof(offset));
				Position = Length + offset;
				break;

		}
		return Position;
	}

	public override void SetLength(long value) {
		Guard.ArgumentNotNegative(value, nameof(value));
		if (value < Length) {
			_source.RemoveRange(value, Length - value);
			if (Position > value)
				Position = value;
		} else {
			// Grow with zeros one bounded block at a time, so growth never allocates its whole size.
			for (var remaining = value - Length; remaining > 0;) {
				var block = (int)Math.Min(remaining, ZeroBlock.Length);
				_source.AddRange(ZeroBlock.AsSpan(0, block));
				remaining -= block;
			}
		}
	}

	/// <summary>
	/// Writes <paramref name="count"/> bytes of <paramref name="buffer"/> from <paramref name="offset"/>, which may be the array's end when nothing is written.
	/// </summary>
	public override void Write(byte[] buffer, int offset, int count) {
		// A stream decorator writes an empty span as an empty array, as Stream allows
		Guard.ArgumentNotNull(buffer, nameof(buffer));
		Guard.ArgumentInRange(offset, 0, buffer.Length, nameof(offset));
		Guard.ArgumentInRange(count, 0, buffer.Length - offset, nameof(count));
		Write(buffer.AsSpan(offset, count));
	}

	public override void Write(ReadOnlySpan<byte> buffer) {
		var updateAmount = (int)Math.Min(Length - Position, buffer.Length);
		var addingAmount = buffer.Length - updateAmount;
		if (updateAmount > 0) // Optimize bellow allocation (10mb clusters will allocate 10mb array)
			_source.UpdateRange(Position, buffer[..updateAmount]);
		if (addingAmount > 0)
			_source.AddRange(buffer[updateAmount..]);
		Position += updateAmount + addingAmount;
		Debug.Assert(Position <= Length);
	}

	public override void WriteByte(byte value) {
		ReadOnlySpan<byte> buffer = stackalloc byte[] { value };
		Write(buffer);
	}

	public virtual byte[] ToArray() => _source.ToArray();

	protected override void Dispose(bool disposing) {
		base.Dispose(disposing);
		if (disposing && _disposeSource && _source is IDisposable disposable)
			disposable.Dispose();
	}

}

