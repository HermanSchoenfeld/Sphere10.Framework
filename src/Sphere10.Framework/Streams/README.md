# Streams

`Stream` implementations, stream decorators and `Tools.Streams` helpers for bounded, buffered, encrypted, hashed, concurrent, fragmented and blocking streams.

This folder holds the core library's `Stream` implementations, stream
decorators and stream helpers. They belong to the `Sphere10.Framework`
namespace in the `Sphere10.Framework` package, except the static
`Tools.Streams` helpers.

Most types here are decorators. `StreamDecorator<TStream>` forwards every
member to an inner stream, and each decorator overrides only what it changes.
A decorator usually comes in a generic form that keeps the inner stream's
type and a non-generic form over `Stream`. `StreamDecoratorExtensions`
provides fluent wrappers such as `AsBounded`, `AsReadOnly`, `AsWriteOnly`,
`AsNonClosing`, `AsConcurrent`, `AsTransactional` and `OnDispose`.
`Tools.Streams` provides helpers such as `RouteStream`, `ReadByteArray`,
`ShiftBytes`, `CompareStreams` and `GZipCompress`. The serializers in
[Serialization](../Serialization/README.md) read and write through these
streams, and `TransactionalStream` in
[Transactions](../Transactions/README.md) adds commit and rollback. The NUnit
fixtures for these types are in
[tests/Sphere10.Framework.Tests/Streams](../../../tests/Sphere10.Framework.Tests/Streams).

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`BackgroundOutputStream`](BackgroundOutputStream.cs) | class | Queues writes and copies them to another stream on a thread-pool thread. |
| [`BitStream`](BitStream.cs) | class | Reads and writes bits in a byte array. |
| [`BlockingStream`](BlockingStream.cs) | class | In-memory channel whose reads block until a writer adds data or calls `SetEndOfStream()`. |
| [`BoundedStream`](BoundedStream.cs) | class | `BoundedStream<Stream>` over any stream. |
| [`BoundedStream<TStream>`](BoundedStream.cs) | class | Confines reads and writes to a segment of the inner stream, with absolute or relative addressing. |
| [`BufferedStream`](BufferedStream.cs) | class | Bounded read-ahead and optional length caching, described [below](#bufferedstream). |
| [`ByteArrayStreamFragmentProvider`](ByteArrayStreamFragmentProvider.cs) | class | `IStreamFragmentProvider` over a list of byte arrays that creates new fragments with a size or generator you choose. |
| [`ConcurrentStream`](ConcurrentStream.cs) | class | Throws `InvalidOperationException` from every member unless the calling thread holds the scope from `EnterAccessScope()`. |
| [`EncryptedStream`](EncryptedStream.cs) | class | `EncryptedStream<Stream>` over any stream. |
| [`EncryptedStream<TStream>`](EncryptedStream.cs) | class | Length-preserving AES encryption with random access, in AES-XTS (the default), which rewrites bytes in place, or in AES-CTR for data written once, described [below](#encrypted-streams). It stores no header, padding or authentication tag, so authenticate the ciphertext separately. |
| [`EncryptedStorageStream`](EncryptedStorageStream.cs) | class | `EncryptedStream<BoundedStream>` behind a 128-byte plain header that records the mode, key number, salt and a check, so storage opens only with its key, described [below](#encrypted-storage). |
| [`StreamEncryptionKey`](StreamEncryptionKey.cs) | class | Numbered key of at least 32 random bytes, or a password slowed by PBKDF2, from which `EncryptedStorageStream` derives each storage's own keys. |
| [`StreamEncryptionMode`](StreamEncryptionMode.cs) | enum | `XTS`, the default, permits rewriting bytes in place (a stream shorter than 16 bytes is combined with a keystream, so rewriting it is as exposed as in CTR); `CTR` is for a stream written once under a fresh initialization vector. |
| [`ExtendedMemoryStream`](ExtendedMemoryStream.cs) | class | Memory stream over an `IBuffer` rather than one contiguous array. |
| [`FragmentedStream`](FragmentedStream.cs) | class | One logical, 64-bit stream over the fragments of an `IStreamFragmentProvider`, such as `ByteArrayStreamFragmentProvider`. |
| [`HashingStream`](HashingStream.cs) | class | Write-only stream that hashes the written bytes and returns the digest from `GetDigest()`. |
| [`IStreamFragmentProvider`](IStreamFragmentProvider.cs) | interface | Maps non-contiguous byte fragments into one logically contiguous byte range for `FragmentedStream`. |
| [`IStreamProvider`](IStreamProvider.cs) | interface | Opens read and write streams for one resource. |
| [`MemoryPagedStream`](MemoryPagedStream.cs) | class | `ExtendedMemoryStream` over an `IMemoryPagedBuffer`; over a backing stream it reads and writes through a bounded page cache, described [below](#memory-paged-streams). |
| [`NonClosingStream`](NonClosingStream.cs) | class | `NonClosingStream<Stream>` over any stream. |
| [`NonClosingStream<TInner>`](NonClosingStream.cs) | class | Leaves the inner stream open when it is closed or disposed. |
| [`OnDisposeStream`](OnDisposeStream.cs) | class | `OnDisposeStream<Stream>` over any stream. |
| [`OnDisposeStream<TInner>`](OnDisposeStream.cs) | class | Runs an action with the inner stream when the decorator is disposed, then disposes as usual. |
| [`ReadOnlyStream`](ReadOnlyStream.cs) | class | `ReadOnlyStream<Stream>` over any stream. |
| [`ReadOnlyStream<TStream>`](ReadOnlyStream.cs) | class | Rejects writes with `NotSupportedException`. |
| [`StreamDecorator`](StreamDecorator.cs) | abstract class | `StreamDecorator<Stream>` for decorators that do not need the inner stream's type. |
| [`StreamDecorator<TStream>`](StreamDecorator.cs) | abstract class | Abstract base that forwards every member to an inner stream, so a subclass overrides only what it changes. |
| [`StreamDecoratorExtensions`](DecoratorExtensions.cs) | static class | Fluent `OnDispose`, `AsBounded`, `AsTransactional`, `AsNonClosing`, `ToNonClosing`, `AsReadOnly`, `AsWriteOnly` and `AsConcurrent` wrappers. |
| [`StreamMappedProperty`](StreamMappedProperty.cs) | static class | `From` and `At` factories that map a property onto a caller-owned stream. |
| [`StreamMappedProperty<T>`](StreamMappedProperty.cs) | class | Reads and writes one serialized value at a fixed stream offset, as [mapped properties](../../../docs/usage/keys-graphs-and-stream-properties.md) describes. |
| [`StreamPipeline`](StreamPipeline.cs) | class | Connects synchronous stream filters through `BlockingStream` channels. |
| [`StreamProfiler`](StreamProfiler.cs) | class | Records the bytes read between `StartListening()` and `StopListening()`. |
| [`Tools.Streams`](StreamTool.cs) | tools | Stream routing, byte-array reading, byte shifting, comparison, file writing, GZip and symmetric encryption helpers. |
| [`WriteOnlyStream`](WriteOnlyStream.cs) | class | `WriteOnlyStream<Stream>` over any stream. |
| [`WriteOnlyStream<TStream>`](WriteOnlyStream.cs) | class | Rejects reads with `NotSupportedException`. |

## Encrypted streams

`EncryptedStream` keeps the stream's length and offsets, and takes the mode with the key and a 16-byte initialization vector:

| Mode | Key | Backing stream | Rewrites in place |
|---|---|---|---|
| `XTS`, the default | 32 or 64 bytes, whose two halves differ | Readable and seekable | Yes, and `SetLength` resizes |
| `CTR` | 16, 24 or 32 bytes | Readable or writable, may be unseekable | No, because a rewritten byte is exposed. `SetLength` and gaps are refused |

- Give every stream under one key a new random initialization vector. In XTS, data unit u of a stream whose vector is v uses the tweaks of
  data unit 0 of a stream whose vector is v + u, and in CTR a repeated counter block repeats the keystream. `EncryptedStorageStream`
  below draws the vector, and a salt from which it derives each storage's own key.
- XTS follows IEEE 1619 with 4,096-byte data units, and ends a stream that is not a whole number of blocks with ciphertext stealing. A
  stream shorter than 16 bytes is combined with a keystream, so rewriting it in place is as exposed as in CTR.
- Resizing an XTS stream, or writing past its end, re-encrypts its last one or two blocks in place. A truncation writes them before the
  backing stream shrinks, so a backing stream left longer by a crash holds the shorter stream up to the intended length, and cutting it
  there recovers the stream. A write that grows the stream can lose the old last blocks to a torn backing write. Keep encrypted data
  that must survive a crash in a transaction, as [encrypted collections](../Transactions/README.md#encrypted-collections) do.

The [core README](../README.md#length-preserving-encrypted-streams) has examples of both modes and what changed for callers of 3.2.7
and 3.2.8.

## Encrypted storage

`EncryptedStream` stores nothing but ciphertext, so its caller keeps the key, the initialization vector and the mode. `EncryptedStorageStream`
keeps all but the key in a header at the start of the storage. Empty storage receives a new header with a random initialization vector and
salt, and other storage must begin with one that the key opens:

```csharp
using var file = File.Open(path, FileMode.OpenOrCreate, FileAccess.ReadWrite);
using var stream = new EncryptedStorageStream(file, new StreamEncryptionKey(1, secret));
stream.Write(data);
```

- A key is either 32 or more random bytes (`new StreamEncryptionKey(number, secret)`), which the caller keeps, or a password
  (`StreamEncryptionKey.FromPassword(number, password)`). `StreamEncryptionKey.Generate(number)` makes random bytes that nobody can read
  back, for storage that lives no longer than the key object.
- A password costs 600,000 PBKDF2-SHA256 iterations unless another count is given, and at most
  `StreamEncryptionKey.MaximumPasswordIterations` (10,000,000). Password storage whose header names more is refused with
  `CryptographicException` before the derivation, because the count is read before the check can prove it.
- Each storage derives its own cipher key with HKDF-SHA256 from the key and the header's salt, after PBKDF2-SHA256 with the header's
  iteration count for a password. An HMAC-SHA256 of the header, under a second derived key, is the check.
- Another key, a key of another number or kind, another mode or a changed header byte fail when the stream is created, with
  `CryptographicException`, `InvalidOperationException` for the mode, or `InvalidDataException` for storage without a header. The
  ciphertext itself is not authenticated.
- `Position`, `Length` and `Seek` count the encrypted bytes only, and `IsNew` tells whether this stream wrote the header.
- XTS is the default. CTR suits storage written once, and refuses `SetLength`.

[Transactions](../Transactions/README.md#encrypted-collections) builds encrypted transactional files and collections on this stream.

## Memory-paged streams

`MemoryPagedStream` is an `ExtendedMemoryStream` over an `IMemoryPagedBuffer`,
so only a bounded set of the stream's pages is held in memory. Constructed
over a backing stream, it reads and writes that stream through the page cache
of a [`MemoryPagedBuffer`](../Collections/MemoryPaged/MemoryPagedBuffer.cs):
page `n` holds the backing stream's bytes from `n × PageSize`, and many small
random reads and writes to a cached page cost one access to the backing stream.

```csharp
using var stream = new MemoryPagedStream(file, leaveOpen: true);
stream.Position = offset;
stream.Write(record);   // lands in a cached page
stream.Flush();         // writes each dirty page once, resizes the file to the stream's length, then flushes it
```

The defaults allow sixteen 64 KiB pages, or 1 MiB of cached pages. Capacity
pressure evicts the least recently used page, unless the constructor's
`pageReapPolicy` selects another order, and saves it first when it is dirty.
`Flush` calls `IMemoryPagedList.Save`, which writes the dirty pages in page
order and keeps every page cached, so a caller that flushes after each
operation keeps its working set. `IMemoryPagedList.Flush` instead saves and
unloads every page.

The backing stream must support reading and seeking; writing and `SetLength`
also need it to be writable. Positions and lengths are 64-bit. The backing
stream grows as pages are written to it, and a shrink reaches it with the next
save, so repeated resizing between saves costs at most one resize. Reads see
pending writes and resizing immediately, and a page reads only the bytes it
holds, so a shrink followed by growth reads zeros rather than older bytes.

Use the backing stream only through the memory-paged stream while it is open.
Instances are not thread safe. Standard `Stream` asynchronous operations use
the same paths. A failed page write leaves the page dirty for a retry. Disposing
the stream disposes the buffer it owns, which saves once, reports any failure
without retrying it, and closes the backing stream only when `leaveOpen` is
`false`; its default is `true`.

Unlike `BufferedStream`, which provides read-ahead and immediate writes, a
memory-paged stream holds writes across seeks. Unlike `TransactionalStream`, it
writes pages straight to the backing stream, with no commit or rollback.


## Fragmented streams

`FragmentedStream` positions and lengths are 64-bit. As with other seekable
streams, the position may be set past the end: a read there returns nothing,
and a write extends the stream with a zero-filled gap, because a provider's
`SetTotalBytes` growth reads as zeros. A provider that buffers implements
`IStreamFragmentProvider.Flush`; the default does nothing.

## BufferedStream

`Sphere10.Framework.BufferedStream` extends `StreamDecorator` with bounded
read-ahead and optional length caching. The two features are independent, so
length caching still works when read buffering is disabled. Writes go to the
source immediately. The default read buffer is 64 KiB
(`BufferedStream.DefaultBufferSize`), and `leaveOpen` defaults to `true`, so
disposal leaves the source open.

```csharp
using System.IO;
using BufferedStream = Sphere10.Framework.BufferedStream;

using var file = File.OpenRead(path);
using var buffered = new BufferedStream(file);
var bytes = new byte[64];
var read = buffered.Read(bytes);
```

Read-ahead can move the source's position beyond the wrapper's logical
`Position`, so use the source only through the wrapper while it is active.
`FlushUnreadData()` returns unread bytes to a seekable source. The
[usage guide](../../../docs/usage/buffered-stream.md) covers ownership, cursor
behavior, the buffering controls and the earlier baseline measurements.

### Measured performance

The table compares an ordinary `FileStream` using its 4 KiB buffer with
`BufferedStream` using a 64 KiB buffer over an unbuffered `FileStream`. It was
measured at commit `586235528` on 3 November 2026 with .NET 10.0.14 on
Windows x64 with 20 logical processors and a warm OS page cache. Each value is
the median of five rounds after two warm-up rounds. Creation, buffer setup,
rewinding, output reset, validation and disposal are outside the timed loop,
and every sample validates its output.

| Workload | FileStream | Sphere10 BufferedStream | FileStream time / Sphere10 time |
|---|---:|---:|---:|
| 4 KiB reads, 64 MiB file | 79.9432 ms | 30.5887 ms | 2.61 times |
| 64 KiB reads, 64 MiB file | 24.7547 ms | 23.9356 ms | 1.03 times |
| 1 MiB reads, 64 MiB file | 20.1919 ms | 18.8083 ms | 1.07 times |
| 1-byte reads, 256 KiB | 3.2805 ms | 3.3748 ms | 0.97 times |
| 8-byte reads, 256 KiB | 0.5481 ms | 0.4537 ms | 1.21 times |
| 64-byte reads, 256 KiB | 0.2371 ms | 0.0925 ms | 2.56 times |
| 256-byte reads, 256 KiB | 0.2646 ms | 0.0548 ms | 4.83 times |
| 250,000 Length queries | 2.3167 ms | 2.3052 ms | 1.00 times |

Larger ratios favor Sphere10. The main benefit is in small-field and 4 KiB
reads, while single-byte, large-read and `Length` results are near parity. The
.NET 64 KiB `System.IO.BufferedStream` was faster for 1-, 8- and 64-byte reads
in this run. The warmed loops allocated no managed memory, which excludes setup
and the retained 64 KiB buffer. These are local diagnostic results rather than
speed guarantees or cold-disk throughput.

### Reproduce the measurements

The explicit NUnit fixture `BufferedStreamPerformanceTests`, in category
`Performance`, compares ordinary and unbuffered `FileStream`, the .NET
`BufferedStream`, and `BufferedStream` with each buffering and length-cache
switch. Because the fixture is `[Explicit]`, it runs only when the filter
selects it. Run it from the Framework repository root:

```powershell
dotnet test tests/Sphere10.Framework.Tests/Sphere10.Framework.Tests.csproj -c Release -p:BuildRevision=0 --filter FullyQualifiedName~BufferedStreamPerformanceTests
```

The fixture writes raw samples, medians and environment details to
`buffered-stream-performance.json` and `buffered-stream-performance.csv` in a
new temporary directory. The NUnit test parameter
`BufferedStreamPerformanceDirectory` selects another directory. Timings carry
no relative-speed assertions. The behavioral fixture is `BufferedStreamTests`,
and the [usage guide](../../../docs/usage/buffered-stream.md#verification)
gives its command.
