# BSOB

Low-memory stores of millions of binary small objects (BSOBs) under binary keys in one transactional file, with an in-memory index of key hashes and a crash-safe purge of stale records.

A BSOB store suits many small values found by a hash of their content, such as signatures, digests and records of seen messages, where an embedded database would cost more memory than the data warrants. Every store appends records to a `TransactionalDynamicStreamPagedList<KeyValuePair<byte[], byte[]>>` from [Transactions](../../Transactions/README.md), which keeps the records next to each other in pages of `pageSize` records, 4096 by default (`Sphere10FrameworkDefaults.BSOBPageSize`). Adding or replacing a key appends a record of the key and its value, and removing a key appends a record of the key without a value, so no record is ever rewritten. Loading reads every record, and the latest record of a key wins.

Memory holds a `CompactLookup<int, TIndexEntry>` from [Lookup](../README.md#lookup) that maps the hash of each key to the index of its latest record. The hash is the MurmurHash3 of the key's bytes, unless the constructor's `keyChecksum` supplies another `IItemChecksummer<byte[]>`. It costs about 20 bytes per key, or 28 with a `DateTime` trait, in arrays that double when full and never shrink. The list adds 8 bytes per record for its page offsets. A read hashes the key, reads the records that the hash names and compares their keys, so keys whose hashes collide are told apart. The file pages cached in memory are bounded by the `maxMemory` of the `Sphere10FrameworkFileDescriptor`, whose default of `int.MaxValue` bytes leaves them effectively unbounded, so a low-memory store passes a budget, as the example below does.

The forms differ in what a value is.

- `BSOBDictionary` maps `byte[]` keys to `byte[]` values and is also an `ILookup<byte[], long>` from each key to the index of its latest record.
- `BSOBDictionary<TTrait>` maps keys to `(TTrait Trait, byte[] Value)` pairs and keeps the trait of each key in memory, so `Purge(before)` drops the keys whose trait comes before a given one, such as values written before a `DateTime`, without reading their records. The trait's serializer must have a constant size.
- `BSOBHashSet` is a set of `byte[]` items, stored as the keys of a `BSOBDictionary` with empty values. A `ProjectedSet<byte[], T>` over it holds items of another type as their serialized bytes.
- A list of blobs needs no BSOB type, because a `TransactionalDynamicStreamPagedList<byte[]>` over `ByteArraySerializer.Instance` stores blobs next to each other and keeps only their page offsets in memory.

Changes wait in uncommitted page files beside the file until `Commit()`. `Rollback()` and disposing without a commit discard them, and a rollback reads the committed records again before its `RolledBack` handlers run. The default access mode loads the records on construction. A store opened with `FileAccessMode.OpenOrCreate` needs `Load()` before use, and a store opened with `FileAccessMode.Read | FileAccessMode.AutoLoad` throws `NotSupportedException` on every change. Each member enters the store's access scope (`ICriticalObject`), so one thread uses a store at a time, and a caller enters `EnterAccessScope()` to group several members. An enumeration reads one record per scope and throws once the store changes. `LoadAsync`, `CommitAsync` and `RollbackAsync` throw `NotSupportedException`, because the scope is a monitor that no wait may hold.

`Purge()` commits, writes the latest record of each kept key to a sibling file named `<file>.purge`, flushes it to disk, creates an empty `<file>.purge.done` mark, moves the sibling over the file and deletes the mark. When a writable store opens, it finishes a purge that a crash interrupted. A sibling with its mark replaces the file, a sibling without a mark is deleted, and a lone mark is deleted. A purge renumbers the kept records from zero, so record indexes read before it no longer apply.

A dictionary enumerates its key-value pairs and, as a lookup, its groupings, so LINQ over one names its item type, as in `dictionary.AsEnumerable<KeyValuePair<byte[], byte[]>>()`, or works on `Keys` and `Values`.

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
| [`BSOBDictionaryBase<TValue, TIndexEntry>`](BSOBDictionaryBase.cs) | abstract class | Appended records, the in-memory lookup of key hashes, transactions, the access scope and the crash-safe purge, with hooks that turn values into stored bytes and lookup entries. |
| [`BSOBHashSet`](BSOBHashSet.cs) | class | Transactional set of `byte[]` items, such as content hashes, stored as the keys of a `BSOBDictionary`. |
