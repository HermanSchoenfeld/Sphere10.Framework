// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Specifies that changing a buffer's length stops the enumerations already running over it.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class BufferEnumerationTests {

	[Test]
	public void ALengthChangeStopsARunningEnumeration([Values] BufferSpanScopeTests.StorageType storage, [Values] LengthChange change, [Values] bool atLastByte) {
		using var cleanup = BufferSpanScopeTests.CreateBuffer(storage, 8, 8 * 8, out var buffer);
		AssertALengthChangeStopsEnumeration(buffer, change, atLastByte);
	}

	[Test]
	public void ALengthChangeStopsARunningEnumerationOfAStreamMappedBuffer([Values] LengthChange change, [Values] bool atLastByte) {
		using var stream = new MemoryStream();
		AssertALengthChangeStopsEnumeration(new StreamMappedBuffer(stream), change, atLastByte);
	}

	/// <summary>A write that changes nothing (an empty update, insert, add or remove, or growth by no bytes) leaves a running enumeration going.</summary>
	[Test]
	public void ANoOpWriteLeavesARunningEnumeration([Values] BufferSpanScopeTests.StorageType storage, [Values] NoOpWrite write) {
		using var cleanup = BufferSpanScopeTests.CreateBuffer(storage, 8, 8 * 8, out var buffer);
		AssertANoOpWriteLeavesEnumeration(buffer, write);
	}

	/// <summary>A write that changes nothing leaves a running enumeration of a stream-mapped buffer going.</summary>
	[Test]
	public void ANoOpWriteLeavesARunningEnumerationOfAStreamMappedBuffer([Values] NoOpWrite write) {
		using var stream = new MemoryStream();
		AssertANoOpWriteLeavesEnumeration(new StreamMappedBuffer(stream), write);
	}

	[Test]
	public void LoadingStopsAnEnumerationTakenBeforeIt() {
		using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
		using var buffer = new MemoryPagedBuffer(stream, 8, 32, autoLoad: false);
		using var enumerator = buffer.GetEnumerator();
		buffer.Load();
		Assert.That(buffer.Count, Is.EqualTo(3));
		Assert.That(() => enumerator.MoveNext(), Throws.TypeOf<InvalidOperationException>());
	}

	private static void AssertANoOpWriteLeavesEnumeration(IBuffer buffer, NoOpWrite write) {
		// The write is made once the enumeration has read the first byte, and leaves the bytes and the enumeration as they were
		buffer.AddRange(new byte[] { 1, 2, 3, 4 }.AsSpan());
		using var enumerator = buffer.GetEnumerator();
		Assert.That(enumerator.MoveNext(), Is.True);
		switch (write) {
			case NoOpWrite.EmptyUpdate:
				buffer.UpdateRange(1, ReadOnlySpan<byte>.Empty);
				break;
			case NoOpWrite.EmptyInsert:
				buffer.InsertRange(1, ReadOnlySpan<byte>.Empty);
				break;
			case NoOpWrite.EmptyAdd:
				buffer.AddRange(ReadOnlySpan<byte>.Empty);
				break;
			case NoOpWrite.EmptyRemove:
				buffer.RemoveRange(1, 0);
				break;
			case NoOpWrite.ExpandByZero:
				buffer.ExpandBy(0);
				break;
			case NoOpWrite.ExpandToCount:
				buffer.ExpandTo(buffer.Count);
				break;
		}
		Assert.That(enumerator.MoveNext(), Is.True);
		Assert.That(enumerator.Current, Is.EqualTo(2));
		Assert.That(buffer.ReadRange(0, buffer.Count).ToArray(), Is.EqualTo(new byte[] { 1, 2, 3, 4 }));
	}

	private static void AssertALengthChangeStopsEnumeration(IBuffer buffer, LengthChange change, bool atLastByte) {
		// Twenty bytes make three pages on a paged buffer, the last of four bytes
		buffer.AddRange(Enumerable.Range(1, 20).Select(value => (byte)value).ToArray().AsSpan());
		using var enumerator = buffer.GetEnumerator();
		for (var read = 0; read < (atLastByte ? 20 : 1); read++)
			Assert.That(enumerator.MoveNext(), Is.True);

		// The next byte is refused even where the change left the current page alone or ended before the enumeration's position
		var count = buffer.Count;
		ChangeLength(buffer, change);
		Assert.That(buffer.Count, Is.Not.EqualTo(count));
		Assert.That(() => enumerator.MoveNext(), Throws.TypeOf<InvalidOperationException>());
	}

	private static void ChangeLength(IBuffer buffer, LengthChange change) {
		switch (change) {
			case LengthChange.Add:
				buffer.Add(99);
				break;
			case LengthChange.AddRange:
				buffer.AddRange(new byte[] { 98, 99 }.AsSpan());
				break;
			case LengthChange.Insert:
				buffer.Insert(10, 99);
				break;
			case LengthChange.InsertRange:
				buffer.InsertRange(10, new byte[] { 98, 99 }.AsSpan());
				break;
			case LengthChange.RemoveAt:
				buffer.RemoveAt(10);
				break;
			case LengthChange.RemoveInside:
				buffer.RemoveRange(10, 3);
				break;
			case LengthChange.RemoveFromEnd:
				buffer.RemoveRange(18, 2);
				break;
			case LengthChange.RemoveLastPage:
				buffer.RemoveRange(16, 4);
				break;
			case LengthChange.ExpandBy:
				buffer.ExpandBy(4);
				break;
			case LengthChange.ExpandTo:
				buffer.ExpandTo(24);
				break;
			case LengthChange.Clear:
				buffer.Clear();
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(change));
		}
	}

	#region Inner Types

	/// <summary>The operations of a buffer that change its length.</summary>
	public enum LengthChange {
		Add,
		AddRange,
		Insert,
		InsertRange,
		RemoveAt,
		RemoveInside,
		RemoveFromEnd,
		RemoveLastPage,
		ExpandBy,
		ExpandTo,
		Clear
	}

	public enum NoOpWrite {
		EmptyUpdate,
		EmptyInsert,
		EmptyAdd,
		EmptyRemove,
		ExpandByZero,
		ExpandToCount
	}

	#endregion
}
