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
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Tests <see cref="InMemoryIndexStorageAttachment{TData}"/> over the slots of an <see cref="ObjectStream{T}"/>. It stores the value of
/// each slot and builds its lookup from a value to the slots that hold it when it opens.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class InMemoryIndexStorageAttachmentTests {

	/// <summary>Verifies that a value lists every slot that holds it, at once and after a reopen.</summary>
	[Test]
	public void ValueListsEverySlotThatHoldsIt() {
		// Two slots share a value
		using var stream = new MemoryStream();
		using (var slots = new Slots(stream)) {
			slots.Append(7);
			slots.Append(8);
			slots.Append(7);
			AssertHolds(slots.Index, 7, 8, 7);
			Assert.That(slots.Index.Contains(9), Is.False);
			Assert.That(slots.Index[9], Is.Empty);
		}
		using var reopened = new Slots(stream);
		AssertHolds(reopened.Index, 7, 8, 7);
	}

	/// <summary>Verifies that an update moves only the updated slot to the new value, also when the value does not change.</summary>
	[Test]
	public void UpdateMovesOnlyTheUpdatedSlot([Values(7, 8)] int newValue) {
		// The old value keeps another slot
		using var stream = new MemoryStream();
		using (var slots = new Slots(stream)) {
			slots.Append(7);
			slots.Append(8);
			slots.Append(7);
			slots.Use(2, newValue);
			AssertHolds(slots.Index, 7, 8, newValue);
		}
		using var reopened = new Slots(stream);
		AssertHolds(reopened.Index, 7, 8, newValue);
	}

	/// <summary>Verifies that a reaped slot is not listed any more, and that a reopen skips it although its value is still stored.</summary>
	[Test]
	public void ReapRemovesOnlyTheReapedSlot() {
		// The value keeps another slot
		using var stream = new MemoryStream();
		using (var slots = new Slots(stream)) {
			slots.Append(7);
			slots.Append(8);
			slots.Append(7);
			slots.Reap(0);
			AssertHolds(slots.Index, null, 8, 7);
		}
		using var reopened = new Slots(stream);
		AssertHolds(reopened.Index, null, 8, 7);
	}

	/// <summary>Verifies that a value which lost its last slot to a reap or an update is gone at once, as it is after a reopen.</summary>
	[Test]
	public void ValueWithoutSlotsIsGone([Values] bool byUpdate) {
		// The other value keeps its slot
		using var stream = new MemoryStream();
		using var slots = new Slots(stream);
		slots.Append(7);
		slots.Append(8);
		if (byUpdate)
			slots.Use(0, 8);
		else
			slots.Reap(0);
		Assert.That(slots.Index.Contains(7), Is.False);
		Assert.That(slots.Index.Count, Is.EqualTo(1));
		Assert.That(slots.Index.Select(group => group.Key), Is.EqualTo(new[] { 8 }));
	}

	/// <summary>Verifies that a reap or an update of a slot that is not listed under its stored value adds no value to the lookup.</summary>
	[Test]
	public void SlotNotListedUnderItsValueAddsNoValue([Values] bool byUpdate) {
		// A reaped slot is not listed, and only the index is told again, as a container would never do it
		using var stream = new MemoryStream();
		using var slots = new Slots(stream);
		slots.Append(7);
		slots.Append(8);
		slots.Reap(0);
		using (slots.EnterAccessScope()) {
			if (byUpdate)
				slots.Index.Update(0, 8);
			else
				slots.Index.Reap(0);
		}
		Assert.That(slots.Index.Contains(7), Is.False);
		Assert.That(slots.Index.Count, Is.EqualTo(1));
		Assert.That(slots.Index[8], Is.EquivalentTo(byUpdate ? new[] { 0L, 1L } : new[] { 1L }));
	}

	/// <summary>Verifies that values which change places in two reaped slots list their new slots, at once and after a reopen.</summary>
	[Test]
	public void ValuesThatChangePlacesListTheirNewSlots() {
		// Slot 0 is used last, and still has value 7, which slot 1 holds by then
		using var stream = new MemoryStream();
		using (var slots = new Slots(stream)) {
			slots.Append(7);
			slots.Append(8);
			slots.Reap(0);
			slots.Reap(1);
			slots.Use(1, 7);
			slots.Use(0, 8);
			AssertHolds(slots.Index, 8, 7);
		}
		using var reopened = new Slots(stream);
		AssertHolds(reopened.Index, 8, 7);
	}

	/// <summary>Verifies that the lookup which an insert or a removal at the end rebuilds leaves out a reaped slot.</summary>
	[Test]
	public void InsertAndRemoveAtTheEndRebuildTheLookup() {
		// The value of the reaped slot is still stored
		using var stream = new MemoryStream();
		using (var slots = new Slots(stream)) {
			slots.Append(7);
			slots.Append(9);
			slots.Append(7);
			slots.Reap(1);
			slots.Insert(3, 8);
			AssertHolds(slots.Index, 7, null, 7, 8);
			slots.Remove(3);
			AssertHolds(slots.Index, 7, null, 7);
		}
		using var reopened = new Slots(stream);
		AssertHolds(reopened.Index, 7, null, 7);
	}

	/// <summary>Verifies that an insert or a removal before the end, which the stored list of values does not support, is refused and changes nothing.</summary>
	[Test]
	public void InsertAndRemoveBeforeTheEndAreRefused() {
		// Only the index is asked, so the slots stay as they are
		using var stream = new MemoryStream();
		using (var slots = new Slots(stream)) {
			slots.Append(7);
			slots.Append(8);
			using (slots.EnterAccessScope()) {
				Assert.That(() => slots.Index.Insert(0, 9), Throws.Exception);
				Assert.That(() => slots.Index.Remove(0), Throws.Exception);
			}
			AssertHolds(slots.Index, 7, 8);
		}
		using var reopened = new Slots(stream);
		AssertHolds(reopened.Index, 7, 8);
	}

	/// <summary>Verifies that a clear of the index alone removes every value from its lookup and from its stored list.</summary>
	[Test]
	public void ClearRemovesTheStoredValuesToo() {
		// The add for slot 0 is accepted only when the stored list is empty
		using var stream = new MemoryStream();
		using var slots = new Slots(stream);
		slots.Append(7);
		slots.Append(8);
		using (slots.EnterAccessScope()) {
			slots.Index.Clear();
			AssertHolds(slots.Index);
			Assert.That(slots.Index.Count, Is.Zero);
			slots.Index.Add(0, 8);
		}
		AssertHolds(slots.Index, 8);
	}

	/// <summary>Verifies that an index whose container is cleared with it takes values from the first slot again, also after a reopen.</summary>
	[Test]
	public void IndexOfAClearedContainerStartsAgain() {
		// The value is used before and after
		using var stream = new MemoryStream();
		using (var slots = new Slots(stream)) {
			slots.Append(7);
			slots.Append(8);
			slots.Clear();
			AssertHolds(slots.Index);
			slots.Append(8);
			AssertHolds(slots.Index, 8);
		}
		using var reopened = new Slots(stream);
		AssertHolds(reopened.Index, 8);
	}

	/// <summary>Verifies that the stored value of a slot is read as a value and as bytes, and stays readable after the slot is reaped.</summary>
	[Test]
	public void ReadReturnsTheStoredValue() {
		// A reaped slot keeps its last value
		using var stream = new MemoryStream();
		using var slots = new Slots(stream);
		slots.Append(7);
		slots.Append(0x01020304);
		slots.Reap(1);
		using var access = slots.EnterAccessScope();
		Assert.That(slots.Index.Read(0), Is.EqualTo(7));
		Assert.That(slots.Index.Read(1), Is.EqualTo(0x01020304));
		Assert.That(slots.Index.ReadBytes(1), Is.EqualTo(new byte[] { 4, 3, 2, 1 }));
	}

	/// <summary>Verifies that a value can only be added for the slot after the last one, and that a refused add changes nothing.</summary>
	[Test]
	public void AddForAnotherSlotIsRefused([Values(0, 2)] long slot) {
		// Slot 1 is the next one
		using var stream = new MemoryStream();
		using var slots = new Slots(stream);
		slots.Append(7);
		using (slots.EnterAccessScope())
			Assert.That(() => slots.Index.Add(slot, 8), Throws.ArgumentException);
		AssertHolds(slots.Index, 7);
	}

	/// <summary>Verifies that values which the given comparer calls equal share one list, at once and after a reopen.</summary>
	[Test]
	public void ValuesAreGroupedByTheGivenComparer() {
		// The comparer ignores the sign
		var comparer = EqualityComparer<int>.Create((left, right) => Math.Abs(left) == Math.Abs(right), Math.Abs);
		using var stream = new MemoryStream();
		using (var slots = new Slots(stream, comparer)) {
			slots.Append(7);
			slots.Append(-7);
			slots.Append(8);
			slots.Reap(0);
			Assert.That(slots.Index[7], Is.EqualTo(new[] { 1L }));
		}
		using var reopened = new Slots(stream, comparer);
		Assert.That(reopened.Index[7], Is.EqualTo(new[] { 1L }));
		Assert.That(reopened.Index.Count, Is.EqualTo(2));
	}

	/// <summary>Verifies that the index agrees with the slots after many random operations over a few values, with reopens between them.</summary>
	[Test]
	public void IndexMatchesTheSlotsAfterRandomOperations() {
		// So few values meet their old slots again and again
		const int values = 4;
		var random = new Random(31337);
		var expected = new List<int?>();
		using var stream = new MemoryStream();
		for (var session = 0; session < 5; session++) {
			using var slots = new Slots(stream);
			AssertHolds(slots.Index, expected.ToArray());
			for (var step = 0; step < 100; step++) {
				var value = random.Next(values);
				var slot = random.Next(expected.Count);
				switch (expected.Count < 3 ? 0 : random.Next(6)) {
					case 0:
						slots.Append(value);
						expected.Add(value);
						break;
					case 1:
						slots.Insert(expected.Count, value);
						expected.Add(value);
						break;
					case 2:
						slots.Remove(expected.Count - 1);
						expected.RemoveAt(expected.Count - 1);
						break;
					case 3 when expected[slot] is not null:
						slots.Reap(slot);
						expected[slot] = null;
						break;
					default:
						slots.Use(slot, value);
						expected[slot] = value;
						break;
				}
				AssertLists(slots.Index, expected, Enumerable.Range(0, values));
			}
		}
	}

	#region Auxiliary methods

	// Asserts that an index has exactly the values of the given slots, where null stands for a reaped slot
	private static void AssertHolds(InMemoryIndexStorageAttachment<int> index, params int?[] expected) {
		// A slot that is also listed under a wrong value shows in the enumeration, and a value without slots must not be listed at all
		var values = expected.OfType<int>().Distinct().ToArray();
		AssertLists(index, expected, values);
		Assert.That(values.Where(value => !index.Contains(value)), Is.Empty);
		Assert.That(index.Select(group => group.Key), Is.EquivalentTo(values));
		Assert.That(index.Count, Is.EqualTo(values.Length));
		Assert.That(index.SelectMany(group => group), Is.EquivalentTo(Enumerable.Range(0, expected.Length).Where(slot => expected[slot] is not null)));
	}

	// Asserts that each of the given values lists exactly the slots that hold it
	private static void AssertLists(InMemoryIndexStorageAttachment<int> index, IList<int?> expected, IEnumerable<int> values) {
		// The order of the slots of a value is not part of the contract
		foreach (var value in values)
			Assert.That(index[value], Is.EquivalentTo(Enumerable.Range(0, expected.Count).Where(slot => expected[slot] == value)), $"Slots of value {value}");
	}

	#endregion

	#region Inner Types

	/// <summary>An object stream whose items have their values in the index, kept in step as a projection index does it.</summary>
	private sealed class Slots : IDisposable {
		private readonly ObjectStream<int> _objects;

		/// <summary>Creates the container in an empty stream, or opens the one the stream already holds.</summary>
		public Slots(Stream stream, IEqualityComparer<int> comparer = null) {
			// The index registers its stream before the container is loaded
			var streams = new ClusteredStreams(stream, 64);
			Index = new InMemoryIndexStorageAttachment<int>(streams, "Values", PrimitiveSerializer<int>.Instance, comparer ?? EqualityComparer<int>.Default);
			streams.RegisterAttachment(Index);
			_objects = new ObjectStream<int>(streams, PrimitiveSerializer<int>.Instance) { OwnsStreams = true };
			if (_objects.RequiresLoad)
				_objects.Load();
		}

		/// <summary>The index under test.</summary>
		public InMemoryIndexStorageAttachment<int> Index { get; }

		/// <summary>Enters the access scope that the caller of the index must hold.</summary>
		public IDisposable EnterAccessScope() => _objects.EnterAccessScope();

		/// <summary>Saves an item with the value in a new slot.</summary>
		public void Append(int value) {
			// The index follows the item
			using var access = EnterAccessScope();
			var slot = _objects.Count;
			_objects.SaveItem(slot, value, ObjectStreamOperationType.Add);
			Index.Add(slot, value);
		}

		/// <summary>Inserts an item with the value at a slot, which rebuilds the lookup.</summary>
		public void Insert(long slot, int value) {
			// The index follows the item
			using var access = EnterAccessScope();
			_objects.SaveItem(slot, value, ObjectStreamOperationType.Insert);
			Index.Insert(slot, value);
		}

		/// <summary>Saves an item with the value in an existing slot, whether the slot is live or reaped.</summary>
		public void Use(long slot, int value) {
			// The index follows the item
			using var access = EnterAccessScope();
			_objects.SaveItem(slot, value, ObjectStreamOperationType.Update);
			Index.Update(slot, value);
		}

		/// <summary>Marks a slot as free.</summary>
		public void Reap(long slot) {
			// The index follows the item
			using var access = EnterAccessScope();
			_objects.ReapItem(slot);
			Index.Reap(slot);
		}

		/// <summary>Removes a slot, which rebuilds the lookup.</summary>
		public void Remove(long slot) {
			// The index follows the item
			using var access = EnterAccessScope();
			_objects.RemoveItem(slot);
			Index.Remove(slot);
		}

		/// <summary>Removes all slots.</summary>
		public void Clear() {
			// The index is detached while the container gives up its streams
			using var access = EnterAccessScope();
			Index.Clear();
			Index.Detach();
			_objects.Clear();
			Index.Attach();
		}

		/// <summary>Closes the container and leaves the stream open.</summary>
		public void Dispose() => _objects.Dispose();
	}

	#endregion
}
