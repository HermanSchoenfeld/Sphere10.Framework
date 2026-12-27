// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>AES stream encryption that preserves byte length and supports independent random access.</summary>
/// <remarks>
/// Writes encrypt and reads decrypt. Partial blocks and arbitrary byte offsets are supported. <see cref="Mode"/> decides whether bytes
/// may be rewritten in place: <see cref="StreamEncryptionMode.XTS"/>, the default, permits it and needs a readable, seekable backing
/// stream, while <see cref="StreamEncryptionMode.CTR"/> is for a stream written once and also works over streams that cannot seek.
/// An XTS stream shorter than 16 bytes is encrypted with a keystream, so rewriting it in place is as exposed as in CTR mode.
/// No header, padding or authentication tag is stored in the stream. Store the initialization vector separately, and give every stream
/// under one key a new random one, because in XTS mode data unit u of a stream whose vector is v takes the tweaks of data unit zero of a
/// stream whose vector is v + u, and in CTR mode a repeated counter block repeats the keystream. <see cref="EncryptedStorageStream"/> draws a
/// vector and a salt for each storage and derives the storage's own key. Authenticate ciphertext separately before decrypting untrusted
/// input. Instances are not thread-safe.
/// Resizing an XTS stream, or writing past its end, re-encrypts its last one or two blocks in place. A truncation writes them before the
/// backing stream shrinks, so a backing stream left longer by a crash holds the shorter stream's ciphertext up to the intended length,
/// and cutting it there recovers the stream. A write that grows the stream rewrites the old last blocks in the same backing write as the
/// new bytes, which a torn write can lose. Neither is atomic, so keep data that must survive a crash in a transaction, as
/// <see cref="EncryptedTransactionalStream"/> does.
/// Seekable streams use absolute positions from zero; non-seekable streams start at the current underlying position.
/// Do not access the underlying stream concurrently or resume after an underlying I/O failure.
/// The key and initialization vector are copied. Ownership applies only to the backing stream.
/// </remarks>
public class EncryptedStream<TStream> : StreamDecorator<TStream>
	where TStream : Stream {
	private const int BufferSize = 81920;
	private const int InitializationVectorSize = 16;
	private readonly CtrCipher _ctr;
	private readonly XtsCipher _xts;
	private readonly bool _leaveOpen;
	private long _position;
	private bool _disposed;

	/// <summary>Creates an encrypting stream over the supplied backing stream.</summary>
	/// <param name="stream">The backing stream. XTS mode needs it readable and seekable; CTR mode needs it readable or writable.</param>
	/// <param name="key">The AES key, copied by the constructor: 32 or 64 bytes in XTS mode, 16, 24 or 32 bytes in CTR mode.</param>
	/// <param name="initializationVector">
	/// The 16-byte initialization vector, copied by the constructor: the tweak of data unit zero in XTS mode, the initial counter in CTR mode.
	/// </param>
	/// <param name="mode">How the stream encrypts. The default, <see cref="StreamEncryptionMode.XTS"/>, permits rewriting bytes in place.</param>
	/// <param name="leaveOpen">Whether disposal leaves the backing stream open. The default is <see langword="false"/>.</param>
	public EncryptedStream(TStream stream, byte[] key, byte[] initializationVector, StreamEncryptionMode mode = StreamEncryptionMode.XTS, bool leaveOpen = false)
		: base(stream) {
		// The arguments every mode shares are checked first
		Guard.ArgumentNotNull(stream, nameof(stream));
		Guard.Argument(stream.CanRead || stream.CanWrite, nameof(stream), "Stream must be readable or writable.");
		Guard.ArgumentNotNull(key, nameof(key));
		Guard.ArgumentNotNull(initializationVector, nameof(initializationVector));
		Guard.Argument(initializationVector.Length == InitializationVectorSize, nameof(initializationVector), "AES requires a 16-byte initialization vector.");

		// Each mode checks its own key length and stream capabilities before its cipher is created
		switch (mode) {
			case StreamEncryptionMode.XTS:
				Guard.Argument(key.Length is 32 or 64, nameof(key), "AES-XTS requires a 32- or 64-byte key.");
				Guard.Argument(stream.CanRead && stream.CanSeek, nameof(stream), "AES-XTS requires a readable, seekable stream, because it rewrites whole blocks.");
				_xts = new XtsCipher(key, initializationVector);
				break;
			case StreamEncryptionMode.CTR:
				Guard.Argument(key.Length is 16 or 24 or 32, nameof(key), "AES requires a 16-, 24- or 32-byte key.");
				_ctr = new CtrCipher(key, initializationVector);
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown stream encryption mode.");
		}
		Mode = mode;
		_leaveOpen = leaveOpen;
	}

	/// <summary>How the stream encrypts.</summary>
	public StreamEncryptionMode Mode { get; }

	public override bool CanRead => !_disposed && InnerStream.CanRead;

	public override bool CanWrite => !_disposed && InnerStream.CanWrite;

	public override bool CanSeek => !_disposed && InnerStream.CanSeek;

	public override long Length {
		get {
			EnsureOpen();
			return InnerStream.Length;
		}
	}

	public override long Position {
		get {
			EnsureOpen();
			return InnerStream.Position;
		}
		set {
			EnsureOpen();
			Guard.ArgumentNotNegative(value, nameof(value));
			InnerStream.Position = value;
		}
	}

	private long CipherPosition => InnerStream.CanSeek ? InnerStream.Position : _position;

	public override int Read(byte[] buffer, int offset, int count) {
		ValidateBuffer(buffer, offset, count);
		return Read(buffer.AsSpan(offset, count));
	}

	public override int Read(Span<byte> buffer) {
		// XTS decrypts the whole blocks around the requested bytes, at most a buffer's worth per call
		EnsureOpen();
		var position = CipherPosition;
		if (Mode == StreamEncryptionMode.XTS) {
			var length = InnerStream.Length;
			var count = (int)Math.Min(Math.Min(buffer.Length, BufferSize), Math.Max(0, length - position));
			if (count > 0)
				ReadPlaintext(position, buffer[..count], length);
			InnerStream.Position = position + count;
			return count;
		}

		// CTR decrypts the bytes read in place
		var readCount = GetReadCount(position, buffer.Length);
		_ctr.ValidateRange(position, readCount);
		var read = InnerStream.Read(buffer[..readCount]);
		_ctr.Transform(buffer[..read], position);
		_position = checked(position + read);
		return read;
	}

	public override int ReadByte() {
		Span<byte> buffer = stackalloc byte[1];
		return Read(buffer) == 0 ? -1 : buffer[0];
	}

	public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) {
		ValidateBuffer(buffer, offset, count);
		return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
	}

	public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) {
		// XTS decrypts the whole blocks around the requested bytes, at most a buffer's worth per call
		EnsureOpen();
		cancellationToken.ThrowIfCancellationRequested();
		var position = CipherPosition;
		if (Mode == StreamEncryptionMode.XTS) {
			var length = InnerStream.Length;
			var count = (int)Math.Min(Math.Min(buffer.Length, BufferSize), Math.Max(0, length - position));
			if (count > 0)
				await ReadPlaintextAsync(position, buffer[..count], length, cancellationToken).ConfigureAwait(false);
			InnerStream.Position = position + count;
			return count;
		}

		// CTR decrypts the bytes read in place
		var readCount = GetReadCount(position, buffer.Length);
		_ctr.ValidateRange(position, readCount);
		var read = await InnerStream.ReadAsync(buffer[..readCount], cancellationToken).ConfigureAwait(false);
		_ctr.Transform(buffer.Span[..read], position);
		_position = checked(position + read);
		return read;
	}

	public override void Write(byte[] buffer, int offset, int count) {
		ValidateBuffer(buffer, offset, count);
		Write(buffer.AsSpan(offset, count));
	}

	public override void Write(ReadOnlySpan<byte> buffer) {
		// XTS rewrites whole blocks, a buffer's worth at a time
		EnsureWritableRange(buffer.Length);
		if (buffer.IsEmpty)
			return;
		if (Mode == StreamEncryptionMode.XTS) {
			while (!buffer.IsEmpty) {
				var count = Math.Min(BufferSize, buffer.Length);
				WriteXts(InnerStream.Position, buffer[..count]);
				buffer = buffer[count..];
			}
			return;
		}

		// CTR encrypts a copy of each chunk, so the caller's buffer is never changed
		using var scratchScope = Tools.Scope.EnterBorrowArrayScope(Math.Min(BufferSize, buffer.Length), clearArray: true);
		var scratch = scratchScope.Item;
		while (!buffer.IsEmpty) {
			var count = Math.Min(scratch.Length, buffer.Length);
			var position = CipherPosition;
			buffer[..count].CopyTo(scratch);
			_ctr.Transform(scratch.AsSpan(0, count), position);
			InnerStream.Write(scratch, 0, count);
			_position = checked(position + count);
			buffer = buffer[count..];
		}
	}

	public override void WriteByte(byte value) {
		Span<byte> buffer = stackalloc byte[1];
		buffer[0] = value;
		Write(buffer);
	}

	public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) {
		ValidateBuffer(buffer, offset, count);
		return WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
	}

	public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) {
		// XTS rewrites whole blocks a buffer's worth at a time: the blocks the chunk changes are decrypted, overwritten and encrypted for the new length
		cancellationToken.ThrowIfCancellationRequested();
		EnsureWritableRange(buffer.Length);
		if (buffer.IsEmpty)
			return;
		if (Mode == StreamEncryptionMode.XTS) {
			while (!buffer.IsEmpty) {
				var count = Math.Min(BufferSize, buffer.Length);
				var position = InnerStream.Position;
				var length = InnerStream.Length;
				var end = position + count;
				XtsCipher.GetWriteRegion(position, end, length, out var regionStart, out var regionEnd);
				using var regionScope = Tools.Scope.EnterBorrowArrayScope((int)(regionEnd - regionStart), clearArray: true);
				var region = regionScope.Item.AsMemory(0, (int)(regionEnd - regionStart));
				var existingEnd = Math.Min(regionEnd, length);
				if (existingEnd > regionStart)
					await ReadPlaintextAsync(regionStart, region[..(int)(existingEnd - regionStart)], length, cancellationToken).ConfigureAwait(false);
				buffer[..count].CopyTo(region[(int)(position - regionStart)..]);
				_xts.Encrypt(region.Span, regionStart, Math.Max(length, end));
				InnerStream.Position = regionStart;
				await InnerStream.WriteAsync(region, cancellationToken).ConfigureAwait(false);
				InnerStream.Position = end;
				buffer = buffer[count..];
			}
			return;
		}

		// CTR encrypts a copy of each chunk, so the caller's buffer is never changed
		using var scratchScope = Tools.Scope.EnterBorrowArrayScope(Math.Min(BufferSize, buffer.Length), clearArray: true);
		var scratch = scratchScope.Item;
		while (!buffer.IsEmpty) {
			var count = Math.Min(scratch.Length, buffer.Length);
			var position = CipherPosition;
			buffer.Span[..count].CopyTo(scratch);
			_ctr.Transform(scratch.AsSpan(0, count), position);
			await InnerStream.WriteAsync(scratch.AsMemory(0, count), cancellationToken).ConfigureAwait(false);
			_position = checked(position + count);
			buffer = buffer[count..];
		}
	}

	public override long Seek(long offset, SeekOrigin origin) {
		EnsureOpen();
		return InnerStream.Seek(offset, origin);
	}

	public override void SetLength(long value) {
		// CTR cannot resize, because growing the backing stream with raw zeroes would decrypt to non-zero plaintext
		EnsureOpen();
		if (Mode == StreamEncryptionMode.CTR)
			throw new NotSupportedException("Resize by writing encrypted bytes to a new stream with a fresh counter.");
		Guard.ArgumentNotNegative(value, nameof(value));
		if (!InnerStream.CanWrite)
			throw new NotSupportedException("The underlying stream is not writable.");
		var length = InnerStream.Length;
		if (value == length)
			return;
		var position = InnerStream.Position;

		// XTS grows by writing encrypted zeroes, a buffer's worth at a time
		if (value > length) {
			using var zeroScope = Tools.Scope.EnterBorrowArrayScope((int)Math.Min(BufferSize, value - length));
			var zeroes = zeroScope.Span;
			zeroes.Clear();
			for (var offset = length; offset < value; offset += zeroes.Length)
				WriteXts(offset, zeroes[..(int)Math.Min(zeroes.Length, value - offset)]);
			InnerStream.Position = position;
			return;
		}

		// XTS shrinks by re-encrypting, for the new length, the new tail and whatever remains of the old one. The bytes are written before the
		// backing stream shrinks, so one that fails or stops in between already holds the shorter stream's ciphertext up to the new length
		var regionStart = Math.Min(XtsCipher.GetTailStart(value), XtsCipher.GetTailStart(length));
		using var regionScope = Tools.Scope.EnterBorrowArrayScope((int)(value - regionStart), clearArray: true);
		var region = regionScope.Span;
		if (!region.IsEmpty) {
			ReadPlaintext(regionStart, region, length);
			_xts.Encrypt(region, regionStart, value);
			InnerStream.Position = regionStart;
			InnerStream.Write(region);
		}

		// The backing stream truncates from the caller's position, so the position it leaves is the one the caller gets back
		InnerStream.Position = position;
		InnerStream.SetLength(value);
	}

	public override void Flush() {
		EnsureOpen();
		InnerStream.Flush();
	}

	public override Task FlushAsync(CancellationToken cancellationToken) {
		EnsureOpen();
		return InnerStream.FlushAsync(cancellationToken);
	}

	public override async Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken) {
		Guard.ArgumentNotNull(destination, nameof(destination));
		Guard.ArgumentGT(bufferSize, 0, nameof(bufferSize));
		EnsureOpen();
		using var bufferScope = Tools.Scope.EnterBorrowArrayScope(bufferSize, clearArray: true);
		var buffer = bufferScope.Item;
		int count;
		while ((count = await ReadAsync(buffer.AsMemory(0, bufferSize), cancellationToken).ConfigureAwait(false)) != 0)
			await destination.WriteAsync(buffer.AsMemory(0, count), cancellationToken).ConfigureAwait(false);
	}

	// StreamDecorator forwards these directly to the backing stream; route every entry point through encryption instead.
	public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback callback, object state) {
		ValidateBuffer(buffer, offset, count);
		EnsureOpen();
		var task = Task<int>.Factory.StartNew(_ => Read(buffer, offset, count), state, CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
		if (callback != null)
			_ = task.ContinueWith(result => callback(result), TaskScheduler.Default);
		return task;
	}

	public override int EndRead(IAsyncResult asyncResult) {
		Guard.Argument(asyncResult is Task<int>, nameof(asyncResult), "Expected the result returned by BeginRead.");
		return ((Task<int>)asyncResult).GetAwaiter().GetResult();
	}

	public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback callback, object state) {
		ValidateBuffer(buffer, offset, count);
		EnsureOpen();
		var task = Task.Factory.StartNew(_ => Write(buffer, offset, count), state, CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
		if (callback != null)
			_ = task.ContinueWith(result => callback(result), TaskScheduler.Default);
		return task;
	}

	public override void EndWrite(IAsyncResult asyncResult) {
		Guard.Argument(asyncResult is Task, nameof(asyncResult), "Expected the result returned by BeginWrite.");
		((Task)asyncResult).GetAwaiter().GetResult();
	}

	public override void Close() {
		Dispose(true);
		GC.SuppressFinalize(this);
	}

	protected override void Dispose(bool disposing) {
		if (_disposed)
			return;
		_disposed = true;
		if (!disposing)
			return;
		using var cleanup = Tools.Scope.ExecuteOnDispose(((IDisposable)_xts ?? _ctr).Dispose);
		if (!_leaveOpen)
			InnerStream.Dispose();
	}

	// Rewrites the blocks one XTS write changes: they are decrypted as they stand, overwritten and encrypted for the new length
	private void WriteXts(long position, ReadOnlySpan<byte> data) {
		// The region covers the written bytes and every tail whose encryption the write changes
		var length = InnerStream.Length;
		var end = position + data.Length;
		XtsCipher.GetWriteRegion(position, end, length, out var regionStart, out var regionEnd);
		using var regionScope = Tools.Scope.EnterBorrowArrayScope((int)(regionEnd - regionStart), clearArray: true);
		var region = regionScope.Span;
		var existingEnd = Math.Min(regionEnd, length);
		if (existingEnd > regionStart)
			ReadPlaintext(regionStart, region[..(int)(existingEnd - regionStart)], length);

		// The bytes beyond the old length all come from the write, because a write never starts past the end
		data.CopyTo(region[(int)(position - regionStart)..]);
		_xts.Encrypt(region, regionStart, Math.Max(length, end));
		InnerStream.Position = regionStart;
		InnerStream.Write(region);
		InnerStream.Position = end;
	}

	// Reads the plaintext of a range in XTS mode: the blocks around it are read and decrypted together and the range copied out
	private void ReadPlaintext(long start, Span<byte> destination, long length) {
		// The region is the range widened to whole blocks and a whole tail
		XtsCipher.GetReadRegion(start, start + destination.Length, length, out var regionStart, out var regionEnd);
		using var regionScope = Tools.Scope.EnterBorrowArrayScope((int)(regionEnd - regionStart), clearArray: true);
		var region = regionScope.Span;
		InnerStream.Position = regionStart;
		InnerStream.ReadExactly(region);
		_xts.Decrypt(region, regionStart, length);
		region.Slice((int)(start - regionStart), destination.Length).CopyTo(destination);
	}

	// Reads the plaintext of a range in XTS mode, awaiting the backing stream
	private async ValueTask ReadPlaintextAsync(long start, Memory<byte> destination, long length, CancellationToken cancellationToken) {
		// The region is the range widened to whole blocks and a whole tail
		XtsCipher.GetReadRegion(start, start + destination.Length, length, out var regionStart, out var regionEnd);
		using var regionScope = Tools.Scope.EnterBorrowArrayScope((int)(regionEnd - regionStart), clearArray: true);
		var region = regionScope.Item.AsMemory(0, (int)(regionEnd - regionStart));
		InnerStream.Position = regionStart;
		await InnerStream.ReadExactlyAsync(region, cancellationToken).ConfigureAwait(false);
		_xts.Decrypt(region.Span, regionStart, length);
		region.Slice((int)(start - regionStart), destination.Length).CopyTo(destination);
	}

	private void EnsureOpen() => ObjectDisposedException.ThrowIf(_disposed, this);

	private void EnsureWritableRange(int count) {
		EnsureOpen();
		if (!InnerStream.CanWrite)
			throw new NotSupportedException("The underlying stream is not writable.");
		Guard.Ensure(!InnerStream.CanSeek || count == 0 || InnerStream.Position <= InnerStream.Length, "Writing past the end would create an unencrypted gap.");
		_ctr?.ValidateRange(CipherPosition, count);
	}

	private int GetReadCount(long position, int count)
		=> InnerStream.CanSeek ? (int)Math.Min(count, Math.Max(0, InnerStream.Length - position)) : count;

	private static void ValidateBuffer(byte[] buffer, int offset, int count) {
		Guard.ArgumentNotNull(buffer, nameof(buffer));
		Guard.ArgumentNotNegative(offset, nameof(offset));
		Guard.ArgumentNotNegative(count, nameof(count));
		Guard.Argument(offset <= buffer.Length && count <= buffer.Length - offset, nameof(count), "Buffer range is invalid.");
	}
}

/// <summary>Stream-typed decorator for length-preserving AES encryption.</summary>
public sealed class EncryptedStream : EncryptedStream<Stream> {
	/// <summary>Creates an encrypting stream over the supplied backing stream.</summary>
	/// <param name="stream">The backing stream. XTS mode needs it readable and seekable; CTR mode needs it readable or writable.</param>
	/// <param name="key">The AES key, copied by the constructor: 32 or 64 bytes in XTS mode, 16, 24 or 32 bytes in CTR mode.</param>
	/// <param name="initializationVector">
	/// The 16-byte initialization vector, copied by the constructor: the tweak of data unit zero in XTS mode, the initial counter in CTR mode.
	/// </param>
	/// <param name="mode">How the stream encrypts. The default, <see cref="StreamEncryptionMode.XTS"/>, permits rewriting bytes in place.</param>
	/// <param name="leaveOpen">Whether disposal leaves the backing stream open. The default is <see langword="false"/>.</param>
	public EncryptedStream(Stream stream, byte[] key, byte[] initializationVector, StreamEncryptionMode mode = StreamEncryptionMode.XTS, bool leaveOpen = false)
		: base(stream, key, initializationVector, mode, leaveOpen) {
	}
}
