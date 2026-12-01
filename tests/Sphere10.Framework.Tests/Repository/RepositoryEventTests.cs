// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Covers the change events of a repository: a base class tells its subclass before its subscribers, a deletion carries the identity, and the
/// decorators hand a subscription to the repository they wrap.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class RepositoryEventTests {

	/// <summary>A deletion tells the subclass and then the subscribers, before and after the entity goes, with its identity.</summary>
	[Test]
	public void ADeletionIsAnnouncedWithItsIdentity() {
		// Record what the subclass and the subscribers hear once the entity is there.
		using var repository = new RecordingRepository();
		repository.Create("one");
		repository.Heard.Clear();
		repository.Deleting += identity => repository.Heard.Add($"Deleting {identity} {repository.Contains(identity)}");
		repository.Deleted += identity => repository.Heard.Add($"Deleted {identity} {repository.Contains(identity)}");

		// Delete the entity.
		repository.Delete(3);

		// The hook runs before the event, and the entity is there before and gone after.
		Assert.That(repository.Heard, Is.EqualTo(new[] { "OnDeleting 3", "Deleting 3 True", "OnDeleted 3", "Deleted 3 False" }));
	}

	/// <summary>The other changes carry the entity and tell the subclass first as well.</summary>
	[Test]
	public void AnAdditionAndAnUpdateAreAnnouncedWithTheirEntity() {
		// Record what the subclass and the subscribers hear.
		using var repository = new RecordingRepository();
		repository.Adding += entity => repository.Heard.Add($"Adding {entity}");
		repository.Added += entity => repository.Heard.Add($"Added {entity}");
		repository.Updating += entity => repository.Heard.Add($"Updating {entity}");
		repository.Updated += entity => repository.Heard.Add($"Updated {entity}");

		// Add an entity and store it again.
		repository.Create("one");
		repository.Update("one");

		// Every step was heard in order.
		Assert.That(repository.Heard,
			Is.EqualTo(new[] { "OnAdding one", "Adding one", "OnAdded one", "Added one", "OnUpdating one", "Updating one", "OnUpdated one", "Updated one" }));
	}

	/// <summary>A decorator and a synchronized repository hand the deletion events of the repository they wrap to their subscribers.</summary>
	[Test]
	public void DecoratorsForwardTheDeletionEvents([Values] bool synchronized) {
		// Subscribe through the wrapper.
		using var repository = new RecordingRepository();
		repository.Create("one");
		IRepository<string, int> wrapper = synchronized ? new SynchronizedRepository<string, int>(repository) : new RepositoryDecorator<string, int>(repository);
		var heard = new List<string>();
		EventHandlerEx<int> deleting = identity => heard.Add($"Deleting {identity}");
		EventHandlerEx<int> deleted = identity => heard.Add($"Deleted {identity}");
		wrapper.Deleting += deleting;
		wrapper.Deleted += deleted;

		// Delete through the wrapper, then unsubscribe and delete once more.
		wrapper.Delete(3);
		wrapper.Deleting -= deleting;
		wrapper.Deleted -= deleted;
		repository.Create("two");
		wrapper.Delete(3);

		// Only the first deletion was heard.
		Assert.That(heard, Is.EqualTo(new[] { "Deleting 3", "Deleted 3" }));
	}

	#region Inner Types

	/// <summary>Keeps strings by their length and records every hook that the base class calls.</summary>
	private sealed class RecordingRepository : SyncRepositoryBase<string, int> {

		private readonly Dictionary<int, string> _entities = new();

		/// <summary>What the subclass and the subscribers heard, in order.</summary>
		public List<string> Heard { get; } = new();

		/// <inheritdoc />
		public override bool TryGet(int identity, out string entity) => _entities.TryGetValue(identity, out entity);

		/// <inheritdoc />
		public override void Create(string entity) {
			// Announce the addition around the change.
			NotifyAdding(entity);
			_entities.Add(entity.Length, entity);
			NotifyAdded(entity);
		}

		/// <inheritdoc />
		public override void Update(string entity) {
			// Announce the update around the change.
			NotifyUpdating(entity);
			_entities[entity.Length] = entity;
			NotifyUpdated(entity);
		}

		/// <inheritdoc />
		public override void Delete(int identity) {
			// Announce the deletion around the change.
			NotifyDeleting(identity);
			Guard.Ensure(_entities.Remove(identity), "No such entity");
			NotifyDeleted(identity);
		}

		/// <inheritdoc />
		public override void Clear() => _entities.Clear();

		/// <inheritdoc />
		protected override void OnAdding(string entity) => Heard.Add($"OnAdding {entity}");

		/// <inheritdoc />
		protected override void OnAdded(string entity) => Heard.Add($"OnAdded {entity}");

		/// <inheritdoc />
		protected override void OnUpdating(string entity) => Heard.Add($"OnUpdating {entity}");

		/// <inheritdoc />
		protected override void OnUpdated(string entity) => Heard.Add($"OnUpdated {entity}");

		/// <inheritdoc />
		protected override void OnDeleting(int identity) => Heard.Add($"OnDeleting {identity}");

		/// <inheritdoc />
		protected override void OnDeleted(int identity) => Heard.Add($"OnDeleted {identity}");

		/// <inheritdoc />
		protected override void DisposeInternal() => _entities.Clear();
	}

	#endregion
}
