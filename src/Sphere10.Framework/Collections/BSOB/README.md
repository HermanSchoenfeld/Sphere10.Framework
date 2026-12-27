# BSOB

Low-memory stores of millions of binary small objects (BSOBs) under binary keys in one transactional file, with an in-memory index of key hashes and a crash-safe purge of stale records.

A BSOB store suits many small values found by a hash of their content, such as signatures, digests and records of seen messages, where an embedded database would cost more memory than the data warrants. Every store appends records to a `TransactionalDynamicStreamPagedList<KeyValuePair<byte[], byte[]>>` from [Transactions](../../Transactions/README.md), which keeps the records next to each other in pages of `pageSize` records, 4096 by default (`Sphere10FrameworkDefaults.BSOBPageSize`). Adding or replacing a key appends a record of the key and its value, and removing a key appends a record of the key without a value, so no record is ever rewritten. Loading reads every record, and the latest record of a key wins.

Memory holds a `CompactLookup<int, TIndexEntry>` from [Lookup](../README.md#lookup) that maps the hash of each key to the index of its latest record. The hash is a `SIPHASH_2_4` of the key's bytes under a random 16-byte key of the store's own, so nobody outside the process can choose keys that share a hash and slow the lookup down. Loading reads every record, so the key is never stored. The constructor's `keyChecksum` can supply another `IItemChecksummer<byte[]>`. It costs about 20 bytes per key, or 28 with a `DateTime` trait, in arrays that double when full and never shrink. The list adds 8 bytes per record for its page offsets. A read hashes the key, reads the records that the hash names and compares their keys, so keys whose hashes collide are told apart. The file pages cached in memory are bounded by the `maxMemory` of the `Sphere10FrameworkFileDescriptor`, whose default of `int.MaxValue` bytes leaves them effectively unbounded, so a low-memory store passes a budget, as the example below does.

Every store implements `IBSOBCollection`, which is an `ILookup<byte[], long>` from each key to the index of its latest record, an `ITransactionalObject`, an `ICriticalObject`, an `ILoadable` and an `IDisposable`, with `Clear()` and `Purge()`. The forms differ in what a value is.

- `BSOBDictionary` maps `byte[]` keys to `byte[]` values.
- `BSOBDictionary<TTrait>` maps keys to `(TTrait Trait, byte[] Value)` pairs and keeps the trait of each key in memory, so `Purge(before)` drops the keys whose trait comes before a given one, such as values written before a `DateTime`, without reading their records. The trait's serializer must have a constant size.
- `BSOBHashSet` is a set of `byte[]` items, stored as the keys of a `BSOBDictionary` with empty values, whose lookup names each item's latest record. A `ProjectedSet<byte[], T>` over it holds items of another type as their serialized bytes.
- A list of blobs needs no BSOB type, because a `TransactionalDynamicStreamPagedList<byte[]>` over `ByteArraySerializer.Instance` stores blobs next to each other and keeps only their page offsets in memory.

Changes wait in uncommitted page files beside the file until `Commit()`. `Rollback()` and disposing without a commit discard them, and a rollback reads the committed records again before its `RolledBack` handlers run. A crash leaves the page files behind, possibly half written, so opening the store for writing rolls them back. A reader cannot discard them, so opening the store with `FileAccessMode.Read` throws `InvalidOperationException` while they wait, until a store opens the file for writing once. The default access mode loads the records on construction, and a constructor that fails closes the file. A store opened with `FileAccessMode.OpenOrCreate` needs `Load()` before use, and a store opened with `FileAccessMode.Read | FileAccessMode.AutoLoad` throws `NotSupportedException` on every change. Each member enters the store's access scope (`ICriticalObject`), so one thread uses a store at a time, and a caller enters `EnterAccessScope()` to group several members. Setting a key through the indexer looks the key up and appends its record under one scope. An enumeration reads one record per scope and throws once the store changes. `LoadAsync`, `CommitAsync` and `RollbackAsync` run their synchronous member on the thread pool, so they must not be awaited inside the access scope, whose monitor the awaiting thread holds.

`Purge()` commits, writes the latest record of each kept key to a sibling file named `<file>.purge` and flushes it to disk. A `FileTransaction` from [IO](../../IO/README.md), whose header is `<file>.purge.txn`, then enlists the store's open file, overwrites it with the sibling's bytes through the uncommitted page files and commits, so the store never lets go of its file, and the sibling is deleted. A transaction whose commit fails keeps its header and the commit's page files. A purge that fails closes the file and opens it again as a new store would, and a store that cannot open its file again stays closed, failing `Commit()` and `Rollback()` until `Load()` opens it. When a writable store opens, it finishes a purge that a crash or failure interrupted: a header left behind reopens its transaction, which commits the file if the transaction was committing and rolls it back otherwise, and a sibling left behind is deleted. A purge renumbers the kept records from zero, so record indexes read before it no longer apply.

A store enumerates its keys and values, or its items, and, as a lookup, its groupings, so LINQ over one names its item type, as in `dictionary.AsEnumerable<KeyValuePair<byte[], byte[]>>()` or `set.ToArray<byte[]>()`, or works on `Keys` and `Values`. Code that reflects on the enumerated type, such as NUnit's collection constraints, may enumerate the groupings, so it is given an array or the `Keys`.

## Example

```csharp
using Sphere10.Framework;

// 256 KB file pages, at most 16 MB of them cached in memory, with uncommitted pages in a .txn folder beside the file
const long PageCache = 16 * 1024 * 1024;
var signatureFile = Sphere10FrameworkFileDescriptor.From("signatures.bsob", Sphere10FrameworkDefaults.TransactionalPageSize, PageCache);

using (var signatures = new BSOBDictionary(signatureFile)) {
	signatures[digest] = signature;  // appends a record
	signatures.Commit();             // the record is in the file from here
	if (signatures.TryGetValue(digest, out var stored))
		Verify(stored);
	signatures.Remove(digest);       // appends a record without a value
	signatures.Purge();              // commits, then drops the replaced and removed records
}

// Each value carries the time it was written, which a purge compares
using (var seen = new BSOBDictionary<DateTime>(Sphere10FrameworkFileDescriptor.From("seen.bsob", Sphere10FrameworkDefaults.TransactionalPageSize, PageCache))) {
	seen[messageHash] = (DateTime.UtcNow, []);
	seen.Commit();
	seen.Purge(DateTime.UtcNow.AddDays(-30));  // drops the keys written more than 30 days ago
}

// A set of content hashes
using (var known = new BSOBHashSet(Sphere10FrameworkFileDescriptor.From("known.bsob", Sphere10FrameworkDefaults.TransactionalPageSize, PageCache))) {
	if (known.Add(contentHash))
		known.Commit();
}

// A list of blobs, read back by index
using (var blobs = new TransactionalDynamicStreamPagedList<byte[]>(
	Sphere10FrameworkFileDescriptor.From("blobs.bsob", Sphere10FrameworkDefaults.TransactionalPageSize, PageCache),
	ByteArraySerializer.Instance,
	Sphere10FrameworkDefaults.BSOBPageSize
)) {
	blobs.Add(signature);
	blobs.Commit();
	var first = blobs.Read(0);
}
```

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`BSOBDictionary`](BSOBDictionary.cs) | class | Transactional dictionary of `byte[]` keys and values in one file, which is also an `ILookup<byte[], long>` of record indexes and purges replaced and removed records. |
| [`BSOBDictionary<TTrait>`](BSOBDictionary.cs) | class | Transactional dictionary whose values carry a constant-size trait, such as a `DateTime`, which memory keeps so that `Purge(before)` drops the keys of earlier traits. |
| [`BSOBDictionaryBase<TValue, TIndexEntry>`](BSOBDictionaryBase.cs) | abstract class | Appended records, the keyed in-memory lookup of key hashes, transactions, crash recovery, the access scope and the purge through a `FileTransaction`, with hooks that turn values into stored bytes and lookup entries. |
| [`BSOBHashSet`](BSOBHashSet.cs) | class | Transactional set of `byte[]` items, such as content hashes, stored as the keys of a `BSOBDictionary`, which is also an `ILookup<byte[], long>` of record indexes. |
| [`IBSOBCollection`](IBSOBCollection.cs) | interface | The BSOB store contract: the `ILookup<byte[], long>` of record indexes, transactions, the access scope, loading, `Clear()` and `Purge()`. |
