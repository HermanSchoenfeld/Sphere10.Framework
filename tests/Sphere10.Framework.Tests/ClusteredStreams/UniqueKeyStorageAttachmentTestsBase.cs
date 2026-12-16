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
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Tests a key store over the slots of an <see cref="ObjectStream{T}"/>. A reaped slot keeps its last key, so a key that was added
/// again elsewhere must stay when the slot that held it before is used or reaped again.
/// </summary>
/// <typeparam name="TStore">The key store, which maps each key to the slot that holds it.</typeparam>
[Category("StorageIntegration")]
public abstract class UniqueKeyStorageAttachmentTestsBase<TStore>
	where TStore : IClusteredStreamsAttachment, IReadOnlyDictionary<long, long> {

	/// <summary>Verifies that two keys which change places in two reaped slots are both found, at once and after a reopen.</summary>
	[Test]
	public void KeysThatChangePlacesAreBothFound() {
		// Slot 0 is used last, and still has key 1, which slot 1 holds by then
		using var stream = new MemoryStream();
		var expected = new Dictionary<long, long> { [1] = 1, [2] = 0 };
		using (var slots = new Slots(this, stream)) {
			slots.Append(1);
			slots.Append(2);
			slots.Reap(0);
			slots.Reap(1);
			slots.Use(1, 1);
			slots.Use(0, 2);
			Assert.That(slots.Store, Is.EquivalentTo(expected));
		}
		using var reopened = new Slots(this, stream);
		Assert.That(reopened.Store, Is.EquivalentTo(expected));
	}

	/// <summary>Verifies that a key which was added again elsewhere stays when the slot that held it before is reaped once more.</summary>
	[Test]
	public void KeyOfAnotherSlotStaysWhenAReapedSlotIsReapedAgain() {
		// Only the store is told twice, because the container would list the slot twice as free
		using var stream = new MemoryStream();
		using var slots = new Slots(this, stream);
		slots.Append(1);
		slots.Reap(0);
		slots.Append(1);
		slots.ReapKeyOnly(0);
		Assert.That(slots.Store, Is.EquivalentTo(new Dictionary<long, long> { [1] = 1 }));
	}

	/// <summary>Verifies that the key a live slot held is gone once the slot has another one, and that a slot can get its own key again.</summary>
	[Test]
	public void UpdateReplacesTheKeyOfALiveSlot([Values(1, 3)] long newKey) {
		// The second slot shows that no other key is touched
		using var stream = new MemoryStream();
		var expected = new Dictionary<long, long> { [newKey] = 0, [2] = 1 };
		using (var slots = new Slots(this, stream)) {
			slots.Append(1);
			slots.Append(2);
			slots.Use(0, newKey);
			Assert.That(slots.Store, Is.EquivalentTo(expected));
		}
		using var reopened = new Slots(this, stream);
		Assert.That(reopened.Store, Is.EquivalentTo(expected));
	}

	/// <summary>Verifies that the key of a reaped slot is gone, at once and after a reopen.</summary>
	[Test]
	public void ReapRemovesTheKeyOfALiveSlot() {
		// The second slot shows that no other key is touched
		using var stream = new MemoryStream();
		var expected = new Dictionary<long, long> { [2] = 1 };
		using (var slots = new Slots(this, stream)) {
			slots.Append(1);
			slots.Append(2);
			slots.Reap(0);
			Assert.That(slots.Store, Is.EquivalentTo(expected));
		}
		using var reopened = new Slots(this, stream);
		Assert.That(reopened.Store, Is.EquivalentTo(expected));
	}

	/// <summary>Creates the key store under test, which is not registered yet.</summary>
	protected abstract TStore CreateStore(ClusteredStreams streams);

	/// <summary>Adds the key of a new slot at the end.</summary>
	protected abstract void AddKey(TStore store, long slot, long key);

	/// <summary>Gives an existing slot a key.</summary>
	protected abstract void UpdateKey(TStore store, long slot, long key);

	/// <summary>Takes the key from a slot.</summary>
	protected abstract void ReapKey(TStore store, long slot);

	#region Inner Types

	/// <summary>An object stream whose items have their keys in the store under test, kept in step as a dictionary does it.</summary>
	private sealed class Slots : IDisposable {
		private readonly UniqueKeyStorageAttachmentTestsBase<TStore> _fixture;
		private readonly ObjectStream<long> _objects;

		/// <summary>Creates the container in an empty stream, or opens the one the stream already holds.</summary>
		public Slots(UniqueKeyStorageAttachmentTestsBase<TStore> fixture, Stream stream) {
			// The store registers its streams before the container is loaded
			_fixture = fixture;
			var streams = new ClusteredStreams(stream, 64);
			Store = fixture.CreateStore(streams);
			streams.RegisterAttachment(Store);
			_objects = new ObjectStream<long>(streams, PrimitiveSerializer<long>.Instance) { OwnsStreams = true };
			if (_objects.RequiresLoad)
				_objects.Load();
		}

		/// <summary>The store under test.</summary>
		public TStore Store { get; }

		/// <summary>Saves an item with the key in a new slot.</summary>
		public void Append(long key) {
			// The key comes first, as in the dictionary for constant-length keys, and the caller of a store holds the access scope
			using var access = _objects.EnterAccessScope();
			_fixture.AddKey(Store, _objects.Count, key);
			_objects.SaveItem(_objects.Count, -key, ObjectStreamOperationType.Add);
		}

		/// <summary>Saves an item with the key in an existing slot, whether the slot is live or reaped.</summary>
		public void Use(long slot, long key) {
			// The key comes first, as in the dictionary for constant-length keys, and the caller of a store holds the access scope
			using var access = _objects.EnterAccessScope();
			_fixture.UpdateKey(Store, slot, key);
			_objects.SaveItem(slot, -key, ObjectStreamOperationType.Update);
		}

		/// <summary>Marks a slot as free.</summary>
		public void Reap(long slot) {
			// The key comes first, as in the dictionary for constant-length keys, and the caller of a store holds the access scope
			using var access = _objects.EnterAccessScope();
			_fixture.ReapKey(Store, slot);
			_objects.ReapItem(slot);
		}

		/// <summary>Takes the key from a slot and leaves the slot as it is.</summary>
		public void ReapKeyOnly(long slot) {
			// The caller of a store holds the access scope
			using var access = _objects.EnterAccessScope();
			_fixture.ReapKey(Store, slot);
		}

		/// <summary>Closes the container and leaves the stream open.</summary>
		public void Dispose() => _objects.Dispose();
	}

	#endregion
}
