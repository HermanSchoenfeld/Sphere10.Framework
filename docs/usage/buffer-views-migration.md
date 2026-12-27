# Buffer views migration

Framework 3.2.8 replaced `IBuffer.AsSpan` with views that keep the viewed bytes in place until they are disposed. The change breaks source and
binary compatibility, although 3.2.8 shipped it under a patch number. 3.3.0 is the first release whose version shows the break. Code built
against 3.2.7 must change where it calls `AsSpan` on an `IBuffer`, implements `IBuffer` or overrides a buffer decorator's `AsSpan`. No
compatibility shims are provided.

## Removed and added members

| 3.2.7 member | Replacement |
|---|---|
| `IBuffer.AsSpan(long index, long count)` | `IBuffer.EnterSpanScope(index, count)` to write, or `IBuffer.EnterReadOnlySpanScope(index, count)` to read |
| `IBufferExtensions.AsSpan(this IBuffer, Range)` and `AsSpan(this IBuffer, Index)` | The `EnterSpanScope` and `EnterReadOnlySpanScope` extensions that take a `Range` or an `Index` |
| `BufferDecorator<TBuffer>.AsSpan` and `MemoryPagedBufferDecorator<TMemoryPagedBuffer>.AsSpan` virtuals | The `EnterSpanScope` and `EnterReadOnlySpanScope` virtuals, which forward to the decorated buffer |

`IBuffer` gained `EnterSpanScope(long index, long count)` and `EnterReadOnlySpanScope(long index, long count)`. A class that implements
`IBuffer` itself must add both. A buffer that cannot lend its bytes in place throws `NotSupportedException`, as `StreamMappedBuffer` and
`BufferAdapter` do. A buffer that can lend them returns `new BufferSpanScope(memory, close)` or `new ReadOnlyBufferSpanScope(memory, close)`,
whose `close` runs once when the view is disposed.

`MemoryBuffer` keeps its own `AsSpan` methods, which return its internal array without a view.

## Rewriting a call

A 3.2.7 call such as

```csharp
var span = buffer.AsSpan(index, count);
span[0] = 1;
```

becomes

```csharp
using (var view = buffer.EnterSpanScope(index, count))
	view.Span[0] = 1;
```

In 3.2.7 `AsSpan` on a paged buffer returned a copy of the bytes, so writes through it were lost. A view writes the buffer in place.

## Rules for views

- A paged buffer (`MemoryPagedBuffer`, `FileMappedBuffer`, `TransactionalFileMappedBuffer` and `MerklePagedBuffer`) views one page at a time.
  A range that crosses a page boundary throws `ArgumentException`. Copy such a range with `ReadRange` or `UpdateRange` instead.
- Each open view pins its page in the cache. With as many views open as the cache holds pages, a read or write that must open another page
  throws `InvalidOperationException`, and a refused write changes nothing.
- While a view is open, `Flush`, `Clear`, `RemoveRange`, an insert inside the buffer, `Commit`, `Rollback` and `Dispose` throw
  `InvalidOperationException`, and so do `FileTransaction.Commit` and `Rollback` when the view is on an enlisted file. On a `MemoryBuffer` every
  operation that changes `Count` throws. Appends, updates, reads and `Save` work.
- Closing a writable view marks its page dirty and raises the page write event, so its writes are saved with the page.
- Disposing a view again, or disposing a copy of it, does nothing.
- A span kept after the view is disposed still points at the same memory, which may no longer belong to the buffer.

## Other buffer, list and dictionary changes in 3.2.8 and 3.3.0

- Paged buffers insert and remove anywhere. In 3.2.7 an insert or remove inside a paged buffer threw `NotSupportedException`. Inside the buffer
  every byte after the change moves one block at a time, so the cost grows with those bytes and the move is not atomic.
- In 3.3.0 a transactional buffer marks such a move until the next commit or rollback. When a process ends with the mark in place, loading the
  file rolls back its uncommitted pages, which may hold a half-finished move.
- In 3.3.0 `MemoryBuffer.ExpandBy` and `ExpandTo` add zeros, as the paged buffers do. Before, growing a `MemoryBuffer` after a remove or
  clear exposed the bytes that the remove or clear had left in its array.
- In 3.3.0 every change of a `MemoryBuffer`'s, paged buffer's or `StreamMappedBuffer`'s length stops the enumerations running over it, whose
  next `MoveNext` throws `InvalidOperationException`. Before, `MemoryBuffer.Clear`, `ExpandBy` and `ExpandTo` went unnoticed, a paged list or
  buffer that lost only whole pages kept enumerating to the end of the current page, and no change made through a `StreamMappedBuffer` was
  noticed at all. A write that changes nothing (an empty write, add, update, insert or remove, `ExpandBy(0)` or `ExpandTo` the count) stops
  nothing on any of these buffers. Before, such a write stopped the enumerations of a `MemoryBuffer`, except growth by no bytes.
- In 3.3.0 a change made while an enumeration stands on its last item also makes the next `MoveNext` throw. This holds for `MemoryBuffer`,
  `StreamMappedBuffer`, `ExtendedList<T>`, `BitVector`, `ColumnarList`, `StreamMappedList<T>` and the recyclable lists
  (`RecyclableListAdapter<T>`, `StreamMappedRecyclableList<T>` and their Merkle forms). Before, such an enumeration ended as if complete, so a
  loop that updated or removed its last item finished quietly.
- In 3.3.0 recycling every item that a recyclable list's enumeration has yet to reach, or clearing the list, stops the enumeration. Before,
  it ended as if complete.
- In 3.3.0 a remove from a `ColumnarList`, and every change of a `FlatMerkleTree`'s `Leafs`, stops the enumerations running over them.
  Before, a `ColumnarList` remove and all leaf changes went unnoticed.
- In 3.3.0 every change of a stream-mapped dictionary (`StreamMappedDictionary<TKey, TValue>` and `StreamMappedDictionaryCLK<TKey, TValue>`)
  stops the enumerations running over its entries, its `Keys` and its `Values`. Before, an update or remove made from the last entry, an add
  from there that filled a freed slot, and a clear from any entry ended the enumeration as if complete. The Merkle and transactional
  dictionaries and `StreamMappedHashSet<TItem>` enumerate through these dictionaries, so the same holds for them.
- In 3.3.0 every change of a `CircularList<TItem>` stops the enumerations running over it. Before, none did, and an add to a full list moved
  the items under the enumeration, which then skipped one.
- In 3.3.0 `StreamMappedBuffer.ExpandTo` throws `ArgumentOutOfRangeException` for fewer bytes than the buffer holds, and `ExpandBy` for a
  negative count, as the other buffers do. Before, both cut the stream short.
- In 3.3.0 loading a transactional file also finishes a rollback that a process ended partway. In 3.2.8 and earlier the rollback marker was not
  recognised on load, and the uncommitted pages loaded as pending changes until the buffer was disposed.
