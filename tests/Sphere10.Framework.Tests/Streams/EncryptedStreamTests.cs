// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Covers <see cref="EncryptedStream{TStream}"/>. The behaviour both modes share runs in both, and the counter, non-seekable stream and
/// exact-write tests run in <see cref="StreamEncryptionMode.CTR"/> mode, the only mode they apply to. <see cref="EncryptedStreamXtsTests"/>
/// covers what only XTS mode does.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class EncryptedStreamTests {
	private static readonly byte[] _initialCounter = "f0f1f2f3f4f5f6f7f8f9fafbfcfdfeff".ToHexByteArray();
	private static readonly byte[] _plaintext = "6bc1bee22e409f96e93d7e117393172aae2d8a571e03ac9c9eb76fac45af8e5130c81c46a35ce411e5fbc1191a0a52eff69f2445df4f9b17ad2b417be66c3710".ToHexByteArray();
	private static readonly byte[] _key = "2b7e151628aed2a6abf7158809cf4f3c".ToHexByteArray();
	private static readonly byte[] _xtsKey = "603deb1015ca71be2b73aef0857d77811f352c073b6108d72d9810a30914dff4".ToHexByteArray();
	private static readonly byte[] _ciphertext = "874d6191b620e3261bef6864990db6ce9806f66b7970fdff8617187bb9fffdff5ae4df3edbd5d35e5b4f09020db03eab1e031dda2fbe03d1792170a0f3009cee".ToHexByteArray();

	// NIST SP 800-38A, appendix F.5: independent AES-128/192/256 CTR known-answer vectors.
	[TestCase("2b7e151628aed2a6abf7158809cf4f3c", "874d6191b620e3261bef6864990db6ce9806f66b7970fdff8617187bb9fffdff5ae4df3edbd5d35e5b4f09020db03eab1e031dda2fbe03d1792170a0f3009cee")]
	[TestCase("8e73b0f7da0e6452c810f32b809079e562f8ead2522c6b7b", "1abc932417521ca24f2b0459fe7e6e0b090339ec0aa6faefd5ccc2c6f4ce8e941e36b26bd1ebc670d1bd1d665620abf74f78a7f6d29809585a97daec58c6b050")]
	[TestCase("603deb1015ca71be2b73aef0857d77811f352c073b6108d72d9810a30914dff4", "601ec313775789a5b7a7f504bbf3d228f443e3ca4d62b59aca84e990cacaf5c52b0930daa23de94ce87017ba2d84988ddfc9c58db67aada613c2dd08457941a6")]
	public void MatchesPublishedVectors(string keyHex, string ciphertextHex) {
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, keyHex.ToHexByteArray(), _initialCounter, leaveOpen: true);
		stream.Write(_plaintext);
		Assert.That(storage.ToArray(), Is.EqualTo(ciphertextHex.ToHexByteArray()));
		stream.Position = 0;
		var result = new byte[_plaintext.Length];
		stream.ReadExactly(result);
		Assert.That(result, Is.EqualTo(_plaintext));
	}

	/// <summary>Every write keeps the stream as long as the plaintext written, and the plaintext reads back.</summary>
	[Test]
	public void EveryWritePreservesLength([Values(0, 1, 10, 15, 16, 17, 31, 64, 100003)] int length, [Values(1, 7, 16, 33)] int chunkSize, [Values] StreamEncryptionMode mode) {
		var plaintext = Enumerable.Range(0, length).Select(index => (byte)index).ToArray();
		var original = (byte[])plaintext.Clone();
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, KeyFor(mode), _initialCounter, mode, leaveOpen: true);
		for (var offset = 0; offset < length; offset += chunkSize) {
			stream.Write(plaintext, offset, Math.Min(chunkSize, length - offset));
			Assert.That(storage.Length, Is.EqualTo(Math.Min(offset + chunkSize, length)));
		}
		stream.Flush();
		Assert.That(storage.Length, Is.EqualTo(length));
		Assert.That(plaintext, Is.EqualTo(original), "Encryption must not mutate caller buffers.");
		stream.Position = 0;
		var result = new byte[length];
		stream.ReadExactly(result);
		Assert.That(result, Is.EqualTo(plaintext));
		Assert.That(stream.ReadByte(), Is.EqualTo(-1));
	}

	/// <summary>Writing in chunks gives the ciphertext of one write.</summary>
	[Test]
	public void WriteChunkingDoesNotChangeCiphertext([Values(1, 10, 17)] int chunkSize, [Values] StreamEncryptionMode mode) {
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, KeyFor(mode), _initialCounter, mode);
		for (var offset = 0; offset < _plaintext.Length; offset += chunkSize)
			stream.Write(_plaintext, offset, Math.Min(chunkSize, _plaintext.Length - offset));
		Assert.That(storage.ToArray(), Is.EqualTo(CiphertextFor(mode)));
	}

	/// <summary>Reading from any offset, and seeking from the end or the current position, decrypts the bytes at that offset.</summary>
	[Test]
	public void SeekingReadsAtCorrectCounterOffset([Values(0, 1, 15, 16, 37)] int offset, [Values] StreamEncryptionMode mode) {
		using var storage = new MemoryStream(CiphertextFor(mode), writable: false);
		storage.Position = offset;
		using var stream = CreateStream(storage, KeyFor(mode), _initialCounter, mode);
		var result = new byte[_plaintext.Length - offset];
		stream.ReadExactly(result);
		Assert.That(result, Is.EqualTo(_plaintext.Skip(offset).ToArray()));
		Assert.That(stream.Seek(-1, SeekOrigin.End), Is.EqualTo(_plaintext.Length - 1));
		Assert.That(stream.ReadByte(), Is.EqualTo(_plaintext[^1]));
		stream.Seek(-2, SeekOrigin.Current);
		Assert.That(stream.ReadByte(), Is.EqualTo(_plaintext[^2]));
	}

	[Test]
	public void ShortNonSeekableReadsPreserveKeystreamPosition() {
		using var storage = new ShortReadStream(new MemoryStream(_ciphertext));
		using var stream = CreateStream(storage, _key, _initialCounter);
		var result = new byte[_plaintext.Length];
		stream.ReadExactly(result);
		Assert.That(result, Is.EqualTo(_plaintext));
		Assert.That(stream.CanSeek, Is.False);
		Assert.That(() => stream.Seek(0, SeekOrigin.Begin), Throws.InstanceOf<NotSupportedException>());
	}

	/// <summary>The asynchronous array, memory and copy members encrypt and decrypt as the synchronous ones do.</summary>
	[Test]
	public async Task AsyncArrayMemoryAndCopyEncryptAndDecrypt([Values] StreamEncryptionMode mode) {
		using var storage = new MemoryStream();
		await using var stream = CreateStream(storage, KeyFor(mode), _initialCounter, mode, leaveOpen: true);
		await stream.WriteAsync(_plaintext, 0, 10, CancellationToken.None);
		await stream.WriteAsync(_plaintext.AsMemory(10));
		await stream.FlushAsync();
		Assert.That(storage.ToArray(), Is.EqualTo(CiphertextFor(mode)));
		stream.Position = 0;
		var result = new byte[_plaintext.Length];
		Assert.That(await stream.ReadAsync(result, 0, 10, CancellationToken.None), Is.EqualTo(10));
		await stream.ReadExactlyAsync(result.AsMemory(10));
		Assert.That(result, Is.EqualTo(_plaintext));
		stream.Position = 0;
		using var destination = new MemoryStream();
		await stream.CopyToAsync(destination, 7, CancellationToken.None);
		Assert.That(destination.ToArray(), Is.EqualTo(_plaintext));
	}

	/// <summary>An asynchronous write or copy keeps its buffer until the backing stream's write completes or fails.</summary>
	[Test]
	public async Task AsyncTransfersRetainTheirScratchUntilUnderlyingWriteCompletes([Values] bool copying, [Values] bool failWrite, [Values] StreamEncryptionMode mode) {
		var ciphertext = CiphertextFor(mode);
		using var storage = new MemoryStream(ciphertext);
		using var destination = new GatedWriteStream(failWrite);
		using var stream = CreateStream(copying ? storage : destination, KeyFor(mode), _initialCounter, mode, leaveOpen: true);
		var operation = copying
			? stream.CopyToAsync(destination, _plaintext.Length, CancellationToken.None)
			: stream.WriteAsync(_plaintext.AsMemory()).AsTask();
		Exception failure = null;
		try {
			await destination.Entered.WaitAsync(TimeSpan.FromSeconds(5));
			Assert.That(operation.IsCompleted, Is.False);
			Assert.That(destination.Length, Is.Zero);
		} finally {
			destination.Release();
			try {
				await operation.WaitAsync(TimeSpan.FromSeconds(5));
			} catch (Exception error) {
				failure = error;
			}
		}
		if (failWrite) {
			Assert.That(failure, Is.SameAs(destination.Error));
			Assert.That(destination.Length, Is.Zero);
		} else {
			Assert.That(failure, Is.Null);
			Assert.That(destination.ToArray(), Is.EqualTo(copying ? _plaintext : ciphertext));
		}
	}

	/// <summary>The byte members and the legacy Begin and End members go through encryption, not straight to the backing stream.</summary>
	[Test]
	public void ByteAndLegacyAsyncOperationsDoNotBypassEncryption([Values] StreamEncryptionMode mode) {
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, KeyFor(mode), _initialCounter, mode);
		stream.WriteByte(_plaintext[0]);
		var state = new object();
		var writeResult = stream.BeginWrite(_plaintext, 1, _plaintext.Length - 1, null, state);
		Assert.That(writeResult.AsyncState, Is.SameAs(state));
		stream.EndWrite(writeResult);
		Assert.That(storage.ToArray(), Is.EqualTo(CiphertextFor(mode)));
		stream.Position = 0;
		Assert.That(stream.ReadByte(), Is.EqualTo(_plaintext[0]));
		var result = new byte[_plaintext.Length];
		result[0] = _plaintext[0];
		var readResult = stream.BeginRead(result, 1, result.Length - 1, null, state);
		Assert.That(stream.EndRead(readResult), Is.EqualTo(result.Length - 1));
		Assert.That(result, Is.EqualTo(_plaintext));
	}

	/// <summary>Disposal closes the backing stream unless it was left open, appends nothing and leaves the stream unusable.</summary>
	[Test]
	public async Task DisposalHonorsLeaveOpen([Values] bool leaveOpen, [Values] bool generic, [Values] bool useAsync, [Values] StreamEncryptionMode mode) {
		using var storage = new DisposalTrackingStream();
		using Stream stream = generic
			? new EncryptedStream<DisposalTrackingStream>(storage, KeyFor(mode), _initialCounter, mode, leaveOpen)
			: new EncryptedStream(storage, KeyFor(mode), _initialCounter, mode, leaveOpen);
		stream.Write(_plaintext.AsSpan(0, 10));
		if (useAsync)
			await stream.DisposeAsync();
		else
			stream.Dispose();
		stream.Close();
		Assert.That(stream.CanRead || stream.CanWrite || stream.CanSeek, Is.False);
		Assert.That(storage.CanWrite, Is.EqualTo(leaveOpen));
		Assert.That(storage.Disposals, Is.EqualTo(leaveOpen ? 0 : 1));
		Assert.That(() => stream.WriteByte(1), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(() => stream.ReadByte(), Throws.InstanceOf<ObjectDisposedException>());
		Assert.That(storage.ToArray().Length, Is.EqualTo(10), "Disposal must not append padding.");
	}

	/// <summary>Without leaveOpen the stream owns its backing stream and disposes it once.</summary>
	[Test]
	public async Task DefaultConstructorOwnsItsUnderlyingStream([Values] bool generic, [Values] bool useAsync, [Values] StreamEncryptionMode mode) {
		using var storage = new DisposalTrackingStream();
		using Stream stream = generic
			? new EncryptedStream<DisposalTrackingStream>(storage, KeyFor(mode), _initialCounter, mode)
			: new EncryptedStream(storage, KeyFor(mode), _initialCounter, mode);
		stream.Write(_plaintext.AsSpan(0, 10));
		if (useAsync)
			await stream.DisposeAsync();
		else
			stream.Dispose();
		stream.Close();
		Assert.That(storage.CanWrite, Is.False);
		Assert.That(storage.Disposals, Is.EqualTo(1));
		Assert.That(storage.ToArray().Length, Is.EqualTo(10), "Disposal must not append padding.");
	}

	/// <summary>The key and initialization vector are copied, so clearing the caller's arrays changes nothing.</summary>
	[Test]
	public void CopiesKeyAndCounterParameters([Values] StreamEncryptionMode mode) {
		var key = (byte[])KeyFor(mode).Clone();
		var counter = (byte[])_initialCounter.Clone();
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, key, counter, mode);
		Array.Clear(key);
		Array.Clear(counter);
		stream.Write(_plaintext);
		Assert.That(storage.ToArray(), Is.EqualTo(CiphertextFor(mode)));
	}

	[Test]
	public void CounterExhaustionFailsBeforeWriting() {
		var counter = Enumerable.Repeat((byte)255, 16).ToArray();
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, _key, counter);
		Assert.That(() => stream.Write(new byte[17]), Throws.InvalidOperationException);
		Assert.That(storage.Length, Is.Zero);
		stream.Write(new byte[16]);
		Assert.That(() => stream.WriteByte(1), Throws.InvalidOperationException);
		Assert.That(storage.Length, Is.EqualTo(16));
	}

	/// <summary>A cancelled asynchronous read or write changes neither the position nor the stream.</summary>
	[Test]
	public async Task CancellationDoesNotAdvanceCipherPosition([Values] StreamEncryptionMode mode) {
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, KeyFor(mode), _initialCounter, mode);
		using var cancellation = new CancellationTokenSource();
		cancellation.Cancel();
		Assert.That(async () => await stream.WriteAsync(_plaintext.AsMemory(), cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
		Assert.That(stream.Position, Is.Zero);
		await stream.WriteAsync(_plaintext);
		stream.Position = 0;
		Assert.That(async () => await stream.ReadAsync(new byte[10].AsMemory(), cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
		Assert.That(stream.Position, Is.Zero);
		Assert.That(storage.ToArray(), Is.EqualTo(CiphertextFor(mode)));
	}

	/// <summary>A key of a length neither mode accepts is refused, and the backing stream stays usable.</summary>
	[Test]
	public void RejectsInvalidKeyLength([Values(0, 15, 17, 33)] int length, [Values] StreamEncryptionMode mode) {
		using var storage = new MemoryStream();
		Assert.That(() => CreateStream(storage, new byte[length], _initialCounter, mode), Throws.ArgumentException);
		Assert.That(storage.CanWrite, Is.True);
	}

	/// <summary>Missing and malformed arguments are refused, and so is a write that would leave an unencrypted gap.</summary>
	[Test]
	public void RejectsInvalidArgumentsAndUnencryptedGaps([Values] StreamEncryptionMode mode) {
		using var storage = new MemoryStream();
		Assert.That(() => CreateStream(null, KeyFor(mode), _initialCounter, mode), Throws.ArgumentNullException);
		Assert.That(() => CreateStream(storage, null, _initialCounter, mode), Throws.ArgumentNullException);
		Assert.That(() => CreateStream(storage, KeyFor(mode), new byte[15], mode), Throws.ArgumentException);
		using var stream = CreateStream(storage, KeyFor(mode), _initialCounter, mode);
		Assert.That(() => stream.Write(null, 0, 1), Throws.ArgumentNullException);
		Assert.That(() => stream.Read(new byte[2], 1, 2), Throws.ArgumentException);
		stream.Position = 2;
		Assert.That(() => stream.WriteByte(1), Throws.InvalidOperationException);
		Assert.That(storage.Length, Is.Zero);
	}

	/// <summary>CTR mode cannot resize, because raw zeroes in the backing stream would decrypt to other bytes.</summary>
	[Test]
	public void CtrModeRefusesResizing() {
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, _key, _initialCounter);
		Assert.That(() => stream.SetLength(20), Throws.InstanceOf<NotSupportedException>());
		Assert.That(storage.Length, Is.Zero);
	}

	[Test]
	public void EofAtLastCounterDoesNotRequireAnotherCounterBlock() {
		var counter = Enumerable.Repeat((byte)255, 16).ToArray();
		using var storage = new MemoryStream();
		using var stream = CreateStream(storage, _key, counter);
		stream.Write(new byte[16]);
		stream.Position = 0;
		var buffer = new byte[64];
		Assert.That(stream.Read(buffer), Is.EqualTo(16));
		Assert.That(buffer, Is.EqualTo(new byte[64]));
		Assert.That(stream.ReadByte(), Is.EqualTo(-1));
	}

	/// <summary>A write after a seek encrypts for its absolute position, so writing regions in any order gives the ciphertext of one write.</summary>
	[Test]
	public void SeekingWritesUseAbsoluteCounterPosition([Values] StreamEncryptionMode mode) {
		using var storage = new MemoryStream(new byte[64], writable: true);
		using var stream = CreateStream(storage, KeyFor(mode), _initialCounter, mode);
		// Write each plaintext region only once, in reverse order.
		for (var offset = 48; offset >= 0; offset -= 16) {
			stream.Position = offset;
			stream.Write(_plaintext.AsSpan(offset, 16));
		}
		Assert.That(storage.ToArray(), Is.EqualTo(CiphertextFor(mode)));
	}

	[Test]
	public async Task NonSeekableAsyncReadsAndWritesUseContinuousCounterPositions() {
		using var storage = new MemoryStream();
		using (var wrapper = new ShortReadStream(storage)) {
			using var writer = CreateStream(wrapper, _key, _initialCounter, leaveOpen: true);
			await writer.WriteAsync(_plaintext.AsMemory(0, 10));
			await writer.WriteAsync(_plaintext.AsMemory(10));
			Assert.That(storage.ToArray(), Is.EqualTo(_ciphertext));
			storage.Position = 0;
			using var reader = CreateStream(wrapper, _key, _initialCounter, leaveOpen: true);
			var result = new byte[_plaintext.Length];
			await reader.ReadExactlyAsync(result);
			Assert.That(result, Is.EqualTo(_plaintext));
		}
	}

	[TestCase(0, 1, false)]
	[TestCase(0, 1, true)]
	[TestCase(7, 10, false)]
	[TestCase(7, 10, true)]
	[TestCase(15, 17, false)]
	[TestCase(15, 17, true)]
	[TestCase(37, 3, false)]
	[TestCase(37, 3, true)]
	public async Task OverwritesTouchOnlyRequestedBytes(int offset, int count, bool useAsync) {
		using var storage = new WriteTrackingStream();
		using var stream = new EncryptedStream<WriteTrackingStream>(storage, _key, _initialCounter, StreamEncryptionMode.CTR, leaveOpen: true);
		stream.Write(_plaintext);
		var originalCiphertext = storage.ToArray();
		storage.Writes.Clear();
		var replacement = Enumerable.Repeat((byte)0xA5, count).ToArray();
		stream.Position = offset;
		if (useAsync)
			await stream.WriteAsync(replacement.AsMemory());
		else
			stream.Write(replacement);
		Assert.That(storage.Writes, Is.EqualTo(new[] { ((long)offset, count) }));
		Assert.That(stream.Position, Is.EqualTo(offset + count));
		Assert.That(storage.Length, Is.EqualTo(_plaintext.Length));
		var updatedCiphertext = storage.ToArray();
		Assert.That(updatedCiphertext.Take(offset), Is.EqualTo(originalCiphertext.Take(offset)));
		Assert.That(updatedCiphertext.Skip(offset + count), Is.EqualTo(originalCiphertext.Skip(offset + count)));
		var expected = (byte[])_plaintext.Clone();
		replacement.CopyTo(expected, offset);
		stream.Position = 0;
		var result = new byte[expected.Length];
		await stream.ReadExactlyAsync(result);
		Assert.That(result, Is.EqualTo(expected));
	}

	/// <summary>A missing initialization vector is refused, and the backing stream stays usable.</summary>
	[Test]
	public void RejectsMissingInitialCounter([Values] StreamEncryptionMode mode) {
		using var storage = new MemoryStream();
		Assert.That(() => new EncryptedStream(storage, KeyFor(mode), null, mode), Throws.ArgumentNullException);
		Assert.That(storage.CanWrite, Is.True);
	}

	[Test]
	public void CounterExhaustionFailsBeforeReading() {
		using var storage = new MemoryStream(new byte[17], writable: false);
		using var stream = new EncryptedStream(storage, _key, Enumerable.Repeat((byte)255, 16).ToArray(), StreamEncryptionMode.CTR);
		Assert.That(() => stream.Read(new byte[17]), Throws.InvalidOperationException);
		Assert.That(storage.Position, Is.Zero);
	}

	// An encrypting stream in a mode, CTR unless a test names another
	private static EncryptedStream CreateStream(Stream stream, byte[] key, byte[] initialCounter, StreamEncryptionMode mode = StreamEncryptionMode.CTR, bool leaveOpen = false)
		=> new(stream, key, initialCounter, mode, leaveOpen);

	// The fixture's key for a mode: AES-128 for CTR and AES-128-XTS, whose key is twice as long, for XTS
	private static byte[] KeyFor(StreamEncryptionMode mode) => mode == StreamEncryptionMode.XTS ? _xtsKey : _key;

	// The ciphertext of the fixture's plaintext: the published vector in CTR mode, and one plain write in XTS mode, whose correctness EncryptedStreamXtsTests establishes
	private static byte[] CiphertextFor(StreamEncryptionMode mode) {
		// CTR has a published vector
		if (mode == StreamEncryptionMode.CTR)
			return _ciphertext;

		// XTS is written once, in one call
		using var storage = new MemoryStream();
		using (var stream = CreateStream(storage, _xtsKey, _initialCounter, mode, leaveOpen: true))
			stream.Write(_plaintext);
		return storage.ToArray();
	}

	private sealed class DisposalTrackingStream : MemoryStream {
		public int Disposals { get; private set; }

		protected override void Dispose(bool disposing) {
			if (disposing)
				Disposals++;
			base.Dispose(disposing);
		}
	}

	private sealed class GatedWriteStream : MemoryStream {
		private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
		private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
		private readonly bool _failWrite;

		public GatedWriteStream(bool failWrite) => _failWrite = failWrite;

		public Task Entered => _entered.Task;

		public IOException Error { get; } = new("Injected asynchronous write failure.");

		public void Release() => _release.TrySetResult();

		public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) {
			_entered.TrySetResult();
			await _release.Task.WaitAsync(cancellationToken);
			if (_failWrite)
				throw Error;
			await base.WriteAsync(buffer, cancellationToken);
		}
	}

	private sealed class WriteTrackingStream : MemoryStream {
		public List<(long Position, int Count)> Writes { get; } = new();

		public override void Write(byte[] buffer, int offset, int count) {
			Writes.Add((Position, count));
			base.Write(buffer, offset, count);
		}

		public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			Write(buffer.ToArray(), 0, buffer.Length);
			return ValueTask.CompletedTask;
		}
	}

	private sealed class ShortReadStream : StreamDecorator {
		public ShortReadStream(Stream stream)
			: base(stream) {
		}

		public override bool CanSeek => false;
		public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
		public override int Read(Span<byte> buffer) => InnerStream.Read(buffer[..Math.Min(3, buffer.Length)]);
		public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
			=> InnerStream.ReadAsync(buffer[..Math.Min(3, buffer.Length)], cancellationToken);
	}
}
