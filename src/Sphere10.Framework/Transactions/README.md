# Transactions

Commit and rollback contracts, nested call-context transactional scopes, and file-backed transactional buffers, streams, lists, dictionaries and hash sets.

`ITransactionalObject` is the shared contract, with `Commit`, `Rollback`, their asynchronous pairs and the `Committing`, `Committed`, `RollingBack` and `RolledBack` events. The file-backed types implement it over `TransactionalFileMappedBuffer`, which pages a file into memory and writes changed pages to separate uncommitted page files. Marker files record each page's state, so an interrupted commit or rollback resumes when the file is next loaded. An insert or remove inside the buffer adds a marker that stays until the next commit or rollback, and loading a file that still has it rolls the uncommitted pages back, because a process that ended partway may have saved a half-finished move. `Commit()` copies the uncommitted pages into the file, and `Rollback()` discards them. Disposing the buffer while changes are still uncommitted rolls them back, except after a commit that began and failed, whose pages stay for the next load to finish, since the file may already hold some of them. `TransactionalStream` exposes that buffer as a seekable stream and is an `ITransactionalFile`, so a `FileTransaction` from [IO](../IO/README.md) can enlist an open stream. `TransactionalList<T>`, `TransactionalDictionary<TKey, TValue>` and `TransactionalHashSet<TItem>` place the stream-mapped collections over a `TransactionalStream`, so their changes become durable only on commit. `TransactionalDynamicStreamPagedList<TItem>` places a `StreamPagedList<TItem>` of dynamic pages over a `TransactionalStream`, so items of any size follow one another in the file, append and remove at the end and persist on commit, and a rollback reads the committed pages again. The [BSOB](../Collections/BSOB/README.md) stores keep their records in one. These types need loading before use, through `Load()` or an auto-load access mode. A list, dictionary or hash set opened with `FileAccessMode.Read` reports `IsReadOnly` and throws `NotSupportedException` on every change.

`TransactionalScopeBase<TTransaction>` is a [Scopes](../Scopes/README.md) `ContextScope` for repository transactions that span nested calls. The first scope for a context name is the root. The scope that calls `BeginTransaction()` owns the transaction, and nested scopes that call it join the same transaction. A nested `Rollback()` only votes for rollback, and the owner's `Commit()` then rolls back instead. Disposing the owning scope closes the transaction, without calling commit or rollback for you. Derive from `SyncTransactionalScope<TTransaction>` or `AsyncTransactionalScope<TTransaction>` depending on whether the transaction API is synchronous or asynchronous, or pass delegates to `ActionTransactionalScope<TTransaction>` or `TaskTransactionalScope<TTransaction>`. The [Streams](../Streams/README.md) domain provides the `AsTransactional` stream extension.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`ActionTransactionalScope<TTransaction>`](ActionTransactionalScope.cs) | class | Synchronous transactional scope whose begin, commit, rollback and close steps are delegates. |
| [`AsyncTransactionalObjectBase`](AsyncTransactionalObjectBase.cs) | abstract class | `TransactionalObjectBase` whose synchronous `Commit` and `Rollback` start the asynchronous versions on a worker and wait. |
| [`AsyncTransactionalScope<TTransaction>`](AsyncTransactionalScope.cs) | abstract class | Transactional scope implemented through asynchronous hooks, whose synchronous members block on them. |
| [`EncryptedTransactionalDictionary<TKey, TValue>`](EncryptedTransactionalDictionary.cs) | class | `TransactionalDictionary<TKey, TValue>` over an `EncryptedTransactionalStream`, described [below](#encrypted-collections). |
| [`EncryptedTransactionalHashSet<TItem>`](EncryptedTransactionalHashSet.cs) | class | `TransactionalHashSet<TItem>` over an `EncryptedTransactionalStream`. |
| [`EncryptedTransactionalList<T>`](EncryptedTransactionalList.cs) | class | `TransactionalList<T>` over an `EncryptedTransactionalStream`. |
| [`EncryptedTransactionalStream`](EncryptedTransactionalStream.cs) | class | Transactional file whose bytes, committed or not, are AES-XTS ciphertext behind a plain header that names the key. |
| [`ITransactionalDictionary<TKey, TValue>`](ITransactionalDictionary.cs) | interface | Stream-mapped dictionary that is also an `ITransactionalObject`. |
| [`ITransactionalFile`](ITransactionalFile.cs) | interface | Transactional object over a file, with its `TransactionalFileDescriptor` and byte-buffer view. |
| [`ITransactionalFilePage<TItem>`](ITransactionalFilePage.cs) | interface | File page that tracks its uncommitted page file and whether it holds uncommitted data. |
| [`ITransactionalHashSet<TItem>`](ITransactionalHashSet.cs) | interface | Disposable stream-mapped hash set that is also an `ITransactionalObject`. |
| [`ITransactionalList<T>`](ITransactionalList.cs) | interface | Stream-mapped list that is also an `ITransactionalObject`. |
| [`ITransactionalObject`](ITransactionalObject.cs) | interface | `Commit`, `Rollback`, `CommitAsync` and `RollbackAsync` with committing, committed, rolling-back and rolled-back events. |
| [`ITransactionalScope`](ITransactionalScope.cs) | interface | Context scope that is a transactional object and can begin a transaction. |
| [`ITransactionalScope<TRootScope>`](ITransactionalScope.cs) | interface | Transactional scope that exposes its root scope as `TRootScope`. |
| [`SyncTransactionalScope<TTransaction>`](SyncTransactionalScope.cs) | abstract class | Transactional scope implemented through synchronous hooks, whose asynchronous members run them on thread-pool tasks. |
| [`TaskTransactionalScope<TTransaction>`](TaskTransactionalScope.cs) | class | Asynchronous transactional scope whose begin, commit, rollback and close steps are task-returning delegates. |
| [`TransactionAction`](TransactionAction.cs) | enum | `Commit` or `Rollback`. |
| [`TransactionalDictionary<TKey, TValue>`](TransactionalDictionary.cs) | class | Stream-mapped dictionary over a `TransactionalStream` whose changes persist on commit. |
| [`TransactionalDynamicStreamPagedList<TItem>`](TransactionalDynamicStreamPagedList.cs) | class | Stream-paged list of dynamic pages over a `TransactionalStream`, whose items of any size persist on commit and whose rollback reloads the committed pages. |
| [`TransactionalFileMappedBuffer`](TransactionalFileMappedBuffer.cs) | class | Memory-paged byte buffer over a file whose changed pages persist on commit or are discarded on rollback. It inserts and removes anywhere by moving the bytes after that point, and commit, rollback and dispose throw while a view is open. |
| [`TransactionalFileMappedListBase<TItem>`](TransactionalFileMappedListBase.cs) | abstract class | File-paged list base that keeps uncommitted pages and marker files beside the file and applies them on commit. |
| [`TransactionalFilePageBase<TItem>`](TransactionalFilePageBase.cs) | abstract class | File page that reads from the committed file or from its uncommitted page file. |
| [`TransactionalHashSet<TItem>`](TransactionalHashSet.cs) | class | Stream-mapped hash set, keyed by item digest, over a transactional dictionary. |
| [`TransactionalList<T>`](TransactionalList.cs) | class | List stored in a file with commit and rollback and in-memory page caching. |
| [`TransactionalObjectBase`](TransactionalObjectBase.cs) | abstract class | Base `ITransactionalObject` that raises the four transaction events through protected notify methods. |
| [`TransactionalScopeBase<TTransaction>`](TransactionalScopeBase.cs) | abstract class | Context scope that owns or joins a transaction, collects rollback votes from nested scopes and closes the transaction when the owner ends. |
| [`TransactionalScopeDecorator<TTransactionalScope>`](TransactionalScopeDecorator.cs) | struct | Struct wrapper that forwards every `ITransactionalScope` member to an inner scope. |
| [`TransactionalStream`](TransactionalStream.cs) | class | Loadable stream over a `TransactionalFileMappedBuffer` for a `TransactionalFileDescriptor`, which a `FileTransaction` can enlist. A rollback that shortens the file moves its position back to the end. |
| [`TransactionalStream<TInnerStream>`](TransactionalStream.cs) | class | Stream decorator whose commit and rollback go to a supplied `ITransactionalObject`. |

## Other programs and the page files

A virus scanner, a search indexer or a backup may open an uncommitted page file or a marker file for a moment. The transactional file is
built so that such a reader is either not noticed or makes the operation fail at once. It never waits for the other program and never
tries again by itself.

- **Open modes.** The buffer opens a page file for writing with `FileShare.Read`, when it first saves a page, saves it again and truncates
  the last page. A reader that itself lets others write and delete, which is how scanners open files, therefore refuses nothing, and a
  second writer is still refused. A reader can see a half-written page file, which means nothing without the markers and the buffer
  that owns it.
- **A refused save.** A reader that shares nothing refuses the open, and the save throws `IOException`. The page stays cached and dirty,
  so `Flush()`, `Commit()` or `Rollback()` can be called again. A refused truncate also leaves the page dirty, so its file is cut to
  size before a commit can copy it.
- **A refused rollback.** On Windows a reader that does not share deletion stops a page file from being deleted, whatever the buffer
  asks for. `Rollback()` then throws `AggregateException` with the refusals. The file itself was not written, the rollback's marker and
  the page files that remain stay beside it, and the buffer is left unloaded: every other call throws `InvalidOperationException`
  until `Rollback()` is called again and succeeds, `Load()` is called, or the file is opened again. A page file that was left is
  therefore never taken for the uncommitted data of a later transaction.
- **A refused commit.** A save that is refused before the commit begins leaves the buffer as it was. Once the commit's marker is
  written, the file may hold some of the commit's pages, so a refusal (a page file that cannot be read or removed) leaves the buffer
  unloaded with its markers. Calling `Commit()` again, `Load()`, or opening the file again finishes the commit. `Rollback()` throws
  `InvalidOperationException` until then, because a commit that began can only be finished.
- **A process that ends.** Loading a file finishes a commit whose marker is beside it, and otherwise reads the file with the saved
  pages and removed-page markers of a transaction that never reached its commit. When that transaction removed the file's last pages
  and left the page before them unchanged, the loaded length ends on that whole page. Before 3.3.1 it took the length of the file's
  own partial last page for it, so finishing the commit cut the file short.
- **Markers.** The marker repository forgets a marker only when its file is gone, so what it knows always matches the folder.
- **Dispose.** Disposing releases the file and the markers' folder also when its flush or rollback is refused, and throws the refusal
  afterwards. A failed constructor that loads the file releases it too. A `FileTransaction` delists and closes every file even when
  closing one of them is refused.

A caller that gets such an exception decides what to do: report it, call the same method again later, or dispose and open the file
again. The collections, streams and [object spaces](../ObjectSpaces/README.md) over a transactional file keep their own state in
memory, so after a refused commit or rollback dispose them and open the file again. None of this changes the file format or the
marker files.

## Encrypted collections

`EncryptedTransactionalList<T>`, `EncryptedTransactionalDictionary<TKey, TValue>` and `EncryptedTransactionalHashSet<TItem>` take the same
arguments as the plain collections, with a `StreamEncryptionKey` after the file descriptor:

```csharp
var key = new StreamEncryptionKey(1, secret);
using var dictionary = new EncryptedTransactionalDictionary<string, string>(Sphere10FrameworkFileDescriptor.From(path), key);
dictionary["name"] = "value";
dictionary.Commit();
```

Each is its plain collection over an `EncryptedTransactionalStream`, which puts an
[`EncryptedStorageStream`](../Streams/README.md#encrypted-storage) over a `TransactionalStream`. The file and its uncommitted page files hold
only the plain header and AES-XTS ciphertext, so the file stays protected when it is copied, backed up or committed on its own.

- The header is read when the file loads, and a new file's header is committed then, so a later rollback keeps the key the file was made
  with. The constructors load with `FileAccessMode.AutoLoad`, the default. Without it nothing is read until `Load()`.
- A wrong key, or a plain file, fails the load with `CryptographicException` or `InvalidDataException`. A constructor that fails closes the
  file again, and after a failed `Load()` disposal closes it. An encrypted file does not open as a plain one either.
- XTS is the only mode, because these files are resized and rewritten in place, which CTR forbids.
- Commit, rollback and the recovery of an interrupted commit are those of the plain file, beneath the encryption.
- Nothing is authenticated. A changed ciphertext byte garbles its block of 16 bytes, and nothing reports it as tampering.

Encrypt an [object space](../ObjectSpaces/README.md) with `ObjectSpaceBuilder.WithEncryption`.
