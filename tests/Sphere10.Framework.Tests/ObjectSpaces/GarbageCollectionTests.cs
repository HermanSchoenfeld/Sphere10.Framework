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
using Sphere10.Framework;

namespace Sphere10.Framework.Tests.ObjectSpaces;

/// <summary>
/// Tests for ObjectSpace garbage collection (GC) functionality.
/// Covers root attributes, eager ID assignment, reference tracking, cascading deletes,
/// cyclic references, diamond references, and the full-scan GarbageCollect() safety net.
/// The stored-reference tests run over memory and file spaces, with and without autosave and Merkle trees, in one session,
/// after the space is reopened and after a file rollback.
/// </summary>
[TestFixture]
[Category("StorageIntegration")]
[Parallelizable(ParallelScope.Children)]
public class GarbageCollectionTests {

	#region Test Model Classes

	/// <summary>
	/// Root dimension type representing a user-managed account.
	/// Root objects are never auto-collected by GC.
	/// </summary>
	[Root]
	public class GCAccount {
		[Identity]
		public string Name { get; set; }
		public GCIdentity Identity { get; set; }

		/// <summary>The head of a chain or cycle of nodes this account keeps alive.</summary>
		public GCNode Node { get; set; }

		/// <summary>A plain field, changed to save the account again without touching its references.</summary>
		public string Note { get; set; }

		/// <summary>Another root object, referenced to show that losing every owner does not collect a root.</summary>
		public GCAccount Partner { get; set; }
		[Transient]
		public bool Dirty { get; set; }
	}

	/// <summary>
	/// Non-root dimension type representing an identity object.
	/// Non-root objects are collected when their in-ref count drops to zero.
	/// </summary>
	public class GCIdentity {
		[Identity]
		public string Key { get; set; }
		[Transient]
		public bool Dirty { get; set; }
	}

	/// <summary>
	/// Non-root dimension type for testing cyclic and diamond reference patterns.
	/// </summary>
	public class GCNode {
		[Identity]
		public string Id { get; set; }
		public GCNode Next { get; set; }

		/// <summary>A second reference, so that a node can reference one object twice, itself more than once, or two other nodes.</summary>
		public GCNode Other { get; set; }

		/// <summary>The root this node belongs to, which makes a node reference the object that keeps it alive.</summary>
		public GCAccount Owner { get; set; }
		[Transient]
		public bool Dirty { get; set; }
	}

	#endregion

	/// <summary>Every storage configuration paired with each boundary it supports. Only a file space can roll back.</summary>
	public static IEnumerable<object[]> BoundaryCases
		=> TestsHelper.AllTestCases.SelectMany(traits => Enum.GetValues<Boundary>()
			.Where(boundary => boundary != Boundary.Rollback || traits.HasFlag(TestTraits.FileMapped))
			.Select(boundary => new object[] { traits, boundary }));

	#region Helper Methods

	/// <summary>
	/// Creates a GC-enabled ObjectSpace with the specified dimensions. Uses memory-mapped storage.
	/// The Account dimension is root, Identity and Node dimensions are non-root.
	/// </summary>
	private ObjectSpace CreateGCObjectSpace(bool includeNodeDimension = false) {
		var builder = new ObjectSpaceBuilder();
		builder
			.AutoLoad()
			.WithGarbageCollection()
			.UseMemoryStream()
			.AddDimension<GCAccount>()
				.WithChangeTrackingVia(x => x.Dirty)
				.UsingEqualityComparer(
					EqualityComparerBuilder.For<GCAccount>().By(x => x.Name)
			)
				.Done()
			.AddDimension<GCIdentity>()
				.WithChangeTrackingVia(x => x.Dirty)
				.UsingEqualityComparer(
					EqualityComparerBuilder.For<GCIdentity>().By(x => x.Key)
			)
				.Done();

		if (includeNodeDimension) {
			builder
				.AddDimension<GCNode>()
					.WithChangeTrackingVia(x => x.Dirty)
					.UsingEqualityComparer(
						EqualityComparerBuilder.For<GCNode>().By(x => x.Id)
				)
					.Done();
		}

		return builder.Build();
	}

	#endregion

	#region Task 3: Root Attribute

	/// <summary>
	/// Test 1: Verify that a dimension marked with [Root] has IsRoot = true in its definition.
	/// </summary>
	[Test]
	public void RootAttribute_SetsIsRootOnDimensionDefinition() {
		using var objectSpace = CreateGCObjectSpace();

		// GCAccount is decorated with [Root] — its dimension should be marked as root
		var accountDimension = objectSpace.Definition.Dimensions
			.First(d => d.ObjectType == typeof(GCAccount));
		Assert.That(accountDimension.IsRoot, Is.True, "GCAccount dimension should be root");

		// GCIdentity has no [Root] attribute — its dimension should NOT be marked as root
		var identityDimension = objectSpace.Definition.Dimensions
			.First(d => d.ObjectType == typeof(GCIdentity));
		Assert.That(identityDimension.IsRoot, Is.False, "GCIdentity dimension should not be root");
	}

	/// <summary>
	/// Test 2: Verify that GC-enabled ObjectSpace requires at least one root dimension.
	/// </summary>
	[Test]
	public void GarbageCollect_RequiresAtLeastOneRootDimension() {
		// Build an ObjectSpace with GC enabled but no root dimensions — should fail validation
		var builder = new ObjectSpaceBuilder();
		builder
			.WithGarbageCollection()
			.UseMemoryStream()
			.AddDimension<GCIdentity>()
				.WithChangeTrackingVia(x => x.Dirty)
				.UsingEqualityComparer(
					EqualityComparerBuilder.For<GCIdentity>().By(x => x.Key)
			)
				.Done();

		// BuildDefinition should throw because no root dimension is present
		Assert.That(() => builder.BuildDefinition(), Throws.Exception);
	}

	#endregion

	#region Task 6: Eager ID Assignment

	/// <summary>
	/// Test 3: After New&lt;T&gt;(), the object should have a valid ObjectSpaceObjectReference 
	/// immediately (before save), proving eager ID assignment.
	/// </summary>
	[Test]
	public void EagerIdAssignment_NewObjectHasRefBeforeSave() {
		using var objectSpace = CreateGCObjectSpace();

		// Create a new account — should eagerly assign an ObjectSpaceObjectReference
		var account = objectSpace.New<GCAccount>();
		account.Name = "EagerTest";

		// The ObjectSpace should have a tracked ref for this object even before saving
		// This is validated indirectly: saving should not throw because the ref is available for serialization
		Assert.That(() => objectSpace.Save(account), Throws.Nothing);
	}

	#endregion

	#region Task 10: GarbageCollect Trait

	/// <summary>
	/// Test: Verify that the GarbageCollect trait is set when WithGarbageCollection() is called.
	/// </summary>
	[Test]
	public void GarbageCollectTrait_IsSetByBuilder() {
		using var objectSpace = CreateGCObjectSpace();
		Assert.That(
			objectSpace.Definition.Traits.HasFlag(ObjectSpaceTraits.GarbageCollect), 
			Is.True,
			"GarbageCollect trait should be set"
		);
	}

	#endregion

	#region Task 9: Root Protection

	/// <summary>
	/// Test 7: Root dimension objects are never auto-collected, even with zero in-refs.
	/// Saving and then performing a full GC should not remove root objects.
	/// </summary>
	[Test]
	public void RootProtection_RootObjectsNeverAutoCollected() {
		using var objectSpace = CreateGCObjectSpace();

		// Create and save a root object (GCAccount) that has no incoming references from other objects
		var account = objectSpace.New<GCAccount>();
		account.Name = "RootProtected";
		objectSpace.Save(account);

		// Run full GC — root objects should survive even with zero in-refs
		objectSpace.GarbageCollect();

		// Verify the account is still accessible (not collected)
		Assert.That(objectSpace.Count<GCAccount>(), Is.EqualTo(1), "Root object should survive GC");
	}

	#endregion

	#region Task 9: GarbageCollect Full Scan

	/// <summary>
	/// Test 11: GarbageCollect() full-scan should find and remove orphaned non-root objects
	/// that were left without any incoming references.
	/// </summary>
	[Test]
	public void GarbageCollect_FullScan_CollectsOrphanedNonRootObjects() {
		using var objectSpace = CreateGCObjectSpace();

		// Create an identity (non-root) and save it standalone — it has no incoming references
		var identity = objectSpace.New<GCIdentity>();
		identity.Key = "Orphan";
		objectSpace.Save(identity);

		// At this point, the identity is saved but nothing references it
		Assert.That(objectSpace.Count<GCIdentity>(), Is.EqualTo(1), "Identity should exist before GC");

		// Run full GC — the orphaned identity should be collected
		objectSpace.GarbageCollect();

		Assert.That(objectSpace.Count<GCIdentity>(), Is.EqualTo(0), "Orphaned non-root object should be collected by full GC");
	}

	#endregion

	#region Cyclic Reference Tests

	/// <summary>
	/// Test: A node that references itself (self-cycle). Saving and loading should work correctly,
	/// and GC should not collect it while a root still references it.
	/// </summary>
	[Test]
	public void CyclicReference_SelfReferencing_SaveAndLoad() {
		using var objectSpace = CreateGCObjectSpace(includeNodeDimension: true);

		// Create a node that points to itself
		var node = objectSpace.New<GCNode>();
		node.Id = "SelfRef";
		node.Next = node;
		objectSpace.Save(node);

		// Create a root account referencing the self-cycling node via a new property is not possible
		// since GCAccount doesn't have a GCNode property; instead verify the node survives on its own
		// by checking the count — a self-referencing non-root object has itself as an in-ref
		Assert.That(objectSpace.Count<GCNode>(), Is.EqualTo(1), "Self-referencing node should exist after save");

		// Flush to ensure data is persisted
		Assert.That(() => objectSpace.Flush(), Throws.Nothing);
	}

	#endregion

	#region General GC Operation

	/// <summary>
	/// Verify that creating a GC-enabled ObjectSpace and performing basic operations doesn't throw.
	/// </summary>
	[Test]
	public void GCObjectSpace_BasicOperations_DoNotThrow() {
		using var objectSpace = CreateGCObjectSpace();

		// Create and save objects
		var identity = objectSpace.New<GCIdentity>();
		identity.Key = "TestKey";
		objectSpace.Save(identity);

		var account = objectSpace.New<GCAccount>();
		account.Name = "TestAccount";
		account.Identity = identity;
		objectSpace.Save(account);

		// Flush should not throw
		Assert.That(() => objectSpace.Flush(), Throws.Nothing);
	}

	/// <summary>
	/// Test that GarbageCollect() is a no-op when GC is not enabled.
	/// </summary>
	[Test]
	public void GarbageCollect_WhenGCDisabled_IsNoOp() {
		// Create a non-GC ObjectSpace (standard behavior)
		var builder = new ObjectSpaceBuilder();
		builder
			.AutoLoad()
			.UseMemoryStream()
			.AddDimension<GCAccount>()
				.WithChangeTrackingVia(x => x.Dirty)
				.UsingEqualityComparer(
					EqualityComparerBuilder.For<GCAccount>().By(x => x.Name)
			)
				.Done()
			.AddDimension<GCIdentity>()
				.WithChangeTrackingVia(x => x.Dirty)
				.UsingEqualityComparer(
					EqualityComparerBuilder.For<GCIdentity>().By(x => x.Key)
			)
				.Done();

		using var objectSpace = builder.Build();

		// GarbageCollect should be a no-op and not throw
		Assert.That(() => objectSpace.GarbageCollect(), Throws.Nothing);
	}

	#endregion

	#region Stored Objects And Layout

	/// <summary>A saved object comes back from storage with its own fields and not as a pointer to itself.</summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.AllTestCases))]
	public void SavedObjectKeepsItsFieldsAfterReopen(TestTraits traits) {
		// One root with a plain field and no references
		using var session = new Session(traits);
		var account = NewAccount(session.Space, "solo");
		account.Note = "a note";
		session.Save(account);
		session.Cross(Boundary.Reopen);

		// Nothing is tracked after the reopen, so the object is read from storage
		var loaded = Account(session.Space, "solo");
		Assert.That(loaded.Note, Is.EqualTo("a note"));
		Assert.That(loaded.Identity, Is.Null);
	}

	/// <summary>The two reference indexes take two reserved streams each in the space's own container, and a space without collection takes none.</summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.AllTestCases))]
	public void ReferenceIndexesTakeFourReservedStreamsOfTheSpace(TestTraits traits) {
		// The Merkle tree of a space has one reserved stream, with or without collection
		using var session = new Session(traits);
		using var plain = TestsHelper.CreateObjectSpace(traits);
		var merkleStreams = traits.HasFlag(TestTraits.Merklized) ? 1 : 0;
		Assert.That(plain.Streams.Header.ReservedStreams, Is.EqualTo(merkleStreams), "A space without collection keeps its layout");
		Assert.That(session.Space.Streams.Header.ReservedStreams, Is.EqualTo(merkleStreams + 4));
	}

	/// <summary>New objects of one type can be saved in another order than they were created in.</summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.AllTestCases))]
	public void NewObjectsOfOneTypeCanBeSavedInAnyOrder(TestTraits traits) {
		// The second object takes the slot whose number the first was given when it was created
		using var session = new Session(traits);
		var space = session.Space;
		var first = NewNode(space, "first");
		var second = NewNode(space, "second");
		space.Save(second);
		space.Save(first);
		Assert.That(space.Get<GCNode>(0), Is.SameAs(second));
		Assert.That(space.Get<GCNode>(1), Is.SameAs(first));
		Assert.That(Nodes(space), Is.EqualTo(new[] { "first", "second" }));
	}

	#endregion

	#region Stored References

	/// <summary>A referenced object survives a save of its owner, the delete of an unrelated object and a full collection.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void ReferencedObjectSurvivesASaveAnUnrelatedDeleteAndAFullCollection(TestTraits traits, Boundary boundary) {
		// Two owners with an identity each
		using var session = new Session(traits);
		var kept = NewAccount(session.Space, "kept", NewIdentity(session.Space, "kept-identity"));
		var other = NewAccount(session.Space, "other", NewIdentity(session.Space, "other-identity"));
		session.Save(kept.Identity, kept, other.Identity, other);
		session.Cross(boundary);

		// The identity of the remaining owner stays through each operation, and the other identity goes with its owner
		var space = session.Space;
		kept = Account(space, "kept");
		kept.Note = "changed";
		session.Save(kept);
		session.Delete(Account(space, "other"));
		space.GarbageCollect();
		Assert.That(Identities(space), Is.EqualTo(new[] { "kept-identity" }));
		Assert.That(Account(space, "kept").Identity.Key, Is.EqualTo("kept-identity"));
		Assert.That(Accounts(space), Is.EqualTo(new[] { "kept" }));

		// The result is what a later session finds
		session.Cross(Boundary.Reopen);
		Assert.That(Identities(session.Space), Is.EqualTo(new[] { "kept-identity" }));
		Assert.That(Account(session.Space, "kept").Identity.Key, Is.EqualTo("kept-identity"));
	}

	/// <summary>An object is collected when its last owner stops referencing it.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void DroppingTheLastReferenceCollectsTheTarget(TestTraits traits, Boundary boundary) {
		// One owner of one identity
		using var session = new Session(traits);
		var account = NewAccount(session.Space, "owner", NewIdentity(session.Space, "identity"));
		session.Save(account.Identity, account);
		session.Cross(boundary);

		// Saving the owner without the reference removes the identity and keeps the owner
		var space = session.Space;
		account = Account(space, "owner");
		account.Identity = null;
		session.Save(account);
		Assert.That(Identities(space), Is.Empty);
		Assert.That(space.Count<GCIdentity>(), Is.Zero);
		Assert.That(Accounts(space), Is.EqualTo(new[] { "owner" }));

		// A new identity takes the freed slot, and no row of the old reference is left to keep it alive
		session.Save(NewIdentity(space, "newcomer"));
		space.GarbageCollect();
		Assert.That(Identities(space), Is.Empty);
	}

	/// <summary>An object is collected when its last owner is deleted.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void DeletingTheLastOwnerCollectsTheTarget(TestTraits traits, Boundary boundary) {
		// One owner of one identity
		using var session = new Session(traits);
		var account = NewAccount(session.Space, "owner", NewIdentity(session.Space, "identity"));
		session.Save(account.Identity, account);
		session.Cross(boundary);

		// The identity goes with its owner
		var space = session.Space;
		session.Delete(Account(space, "owner"));
		Assert.That(Identities(space), Is.Empty);
		Assert.That(Accounts(space), Is.Empty);
	}

	/// <summary>A shared object survives the delete of its first owner and is collected with its last.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void SharedObjectSurvivesItsFirstOwnerAndGoesWithItsLast(TestTraits traits, Boundary boundary) {
		// Two owners of one identity
		using var session = new Session(traits);
		var identity = NewIdentity(session.Space, "shared");
		var first = NewAccount(session.Space, "first", identity);
		var second = NewAccount(session.Space, "second", identity);
		session.Save(identity, first, second);
		session.Cross(boundary);

		// The identity stays while one owner is left
		var space = session.Space;
		session.Delete(Account(space, "first"));
		Assert.That(Identities(space), Is.EqualTo(new[] { "shared" }));
		Assert.That(Account(space, "second").Identity.Key, Is.EqualTo("shared"));

		// It goes with the last owner
		session.Delete(Account(space, "second"));
		Assert.That(Identities(space), Is.Empty);
	}

	/// <summary>A chain of objects is kept by the root at its head and collected with that root.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void DeletingTheRootCollectsItsWholeChain(TestTraits traits, Boundary boundary) {
		// A root, then three nodes in a row
		using var session = new Session(traits);
		var third = NewNode(session.Space, "third");
		var second = NewNode(session.Space, "second", third);
		var first = NewNode(session.Space, "first", second);
		var account = NewAccount(session.Space, "owner", node: first);
		session.Save(third, second, first, account);
		session.Cross(boundary);

		// A full collection reaches every node through the root
		var space = session.Space;
		space.GarbageCollect();
		Assert.That(Nodes(space), Is.EqualTo(new[] { "first", "second", "third" }));
		Assert.That(Account(space, "owner").Node.Next.Next.Id, Is.EqualTo("third"));

		// Deleting the root removes node after node
		session.Delete(Account(space, "owner"));
		Assert.That(Nodes(space), Is.Empty);
	}

	/// <summary>Cutting a chain collects the part behind the cut and keeps the part before it.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void CuttingAChainCollectsOnlyItsTail(TestTraits traits, Boundary boundary) {
		// A root, then three nodes in a row
		using var session = new Session(traits);
		var third = NewNode(session.Space, "third");
		var second = NewNode(session.Space, "second", third);
		var first = NewNode(session.Space, "first", second);
		var account = NewAccount(session.Space, "owner", node: first);
		session.Save(third, second, first, account);
		session.Cross(boundary);

		// The first node lets go of the second, which takes the third with it
		var space = session.Space;
		first = Account(space, "owner").Node;
		first.Next = null;
		session.Save(first);
		Assert.That(Nodes(space), Is.EqualTo(new[] { "first" }));
		Assert.That(Accounts(space), Is.EqualTo(new[] { "owner" }));
	}

	/// <summary>A cycle a root can reach survives a full collection, and a cycle no root can reach is collected by it.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void ReachableCycleSurvivesAndUnreachableCycleIsCollected(TestTraits traits, Boundary boundary) {
		// Two roots, each at the head of a cycle of two nodes
		using var session = new Session(traits);
		var keptA = NewNode(session.Space, "kept-a");
		var keptB = NewNode(session.Space, "kept-b", keptA);
		keptA.Next = keptB;
		var lostA = NewNode(session.Space, "lost-a");
		var lostB = NewNode(session.Space, "lost-b", lostA);
		lostA.Next = lostB;
		var keeper = NewAccount(session.Space, "keeper", node: keptA);
		var loser = NewAccount(session.Space, "loser", node: lostA);
		session.Save(keptA, keptB, lostA, lostB, keeper, loser);
		session.Cross(boundary);

		// Each node of the second cycle still has the other as its owner, so only the full collection removes them
		var space = session.Space;
		session.Delete(Account(space, "loser"));
		space.GarbageCollect();
		Assert.That(Nodes(space), Is.EqualTo(new[] { "kept-a", "kept-b" }));
		var head = Account(space, "keeper").Node;
		Assert.That(head.Id, Is.EqualTo("kept-a"));
		Assert.That(head.Next.Id, Is.EqualTo("kept-b"));
		Assert.That(head.Next.Next, Is.SameAs(head));

		// The surviving cycle loads again in a later session
		session.Cross(Boundary.Reopen);
		head = Account(session.Space, "keeper").Node;
		Assert.That(head.Next.Next, Is.SameAs(head));
		Assert.That(Nodes(session.Space), Is.EqualTo(new[] { "kept-a", "kept-b" }));
	}

	/// <summary>A root object that nothing references survives every collection and goes only by an explicit delete.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void RootObjectWithNoReferencesSurvivesEverythingButItsOwnDelete(TestTraits traits, Boundary boundary) {
		// A root without references beside a root that owns an identity
		using var session = new Session(traits);
		var lonely = NewAccount(session.Space, "lonely");
		var other = NewAccount(session.Space, "other", NewIdentity(session.Space, "other-identity"));
		session.Save(lonely, other.Identity, other);
		session.Cross(boundary);

		// A dropped reference, a delete and a full collection leave it alone
		var space = session.Space;
		other = Account(space, "other");
		other.Identity = null;
		session.Save(other);
		session.Delete(other);
		space.GarbageCollect();
		Assert.That(Accounts(space), Is.EqualTo(new[] { "lonely" }));

		// So does a later session, until the object itself is deleted
		session.Cross(Boundary.Reopen);
		session.Space.GarbageCollect();
		Assert.That(Accounts(session.Space), Is.EqualTo(new[] { "lonely" }));
		session.Delete(Account(session.Space, "lonely"));
		Assert.That(Accounts(session.Space), Is.Empty);
	}

	/// <summary>A root object is not collected when the last object that referenced it lets go of it or is deleted.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void RootObjectSurvivesLosingItsLastOwner(TestTraits traits, Boundary boundary) {
		// Two roots reference a third root
		using var session = new Session(traits);
		var partner = NewAccount(session.Space, "partner");
		var first = NewAccount(session.Space, "first");
		var second = NewAccount(session.Space, "second");
		first.Partner = partner;
		second.Partner = partner;
		session.Save(partner, first, second);
		session.Cross(boundary);

		// One owner lets go and the other is deleted, which leaves the third root without an owner
		var space = session.Space;
		first = Account(space, "first");
		first.Partner = null;
		session.Save(first);
		session.Delete(Account(space, "second"));
		Assert.That(Accounts(space), Is.EqualTo(new[] { "first", "partner" }));
		space.GarbageCollect();
		Assert.That(Accounts(space), Is.EqualTo(new[] { "first", "partner" }));
	}

	/// <summary>A reference that moves from one owner to another keeps its target, whichever owner is saved first.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void MovingAReferenceToAnotherOwnerKeepsTheTarget(TestTraits traits, Boundary boundary) {
		// One identity with an owner, beside a root without one
		using var session = new Session(traits);
		var identity = NewIdentity(session.Space, "moved");
		var from = NewAccount(session.Space, "from", identity);
		var to = NewAccount(session.Space, "to");
		session.Save(identity, from, to);
		session.Cross(boundary);

		// A flush saves the owner that lets go first, and an explicit caller saves the owner that takes over first
		var space = session.Space;
		from = Account(space, "from");
		to = Account(space, "to");
		to.Identity = from.Identity;
		from.Identity = null;
		session.Save(to, from);
		Assert.That(Identities(space), Is.EqualTo(new[] { "moved" }));

		// The new owner holds the identity in a later session
		session.Cross(Boundary.Reopen);
		Assert.That(Account(session.Space, "to").Identity.Key, Is.EqualTo("moved"));
		Assert.That(Account(session.Space, "from").Identity, Is.Null);
		Assert.That(Identities(session.Space), Is.EqualTo(new[] { "moved" }));
	}

	#endregion

	#region Cycles And Repeated References

	/// <summary>An object that references itself, here twice, is stored and read as one object, and its own references do not keep it alive.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void SelfReferencingObjectGoesWithItsLastOwner(TestTraits traits, Boundary boundary) {
		// A node under a root, whose two references both name the node itself
		using var session = new Session(traits);
		var loop = NewNode(session.Space, "loop");
		loop.Next = loop;
		loop.Other = loop;
		session.Save(loop, NewAccount(session.Space, "owner", node: loop));
		session.Cross(boundary);

		// A full collection keeps it, and it reads back as one object that points at itself
		var space = session.Space;
		space.GarbageCollect();
		loop = Account(space, "owner").Node;
		Assert.That(loop.Next, Is.SameAs(loop));
		Assert.That(loop.Other, Is.SameAs(loop));
		Assert.That(Nodes(space), Is.EqualTo(new[] { "loop" }));

		// Its only owner lets go, and the references it has to itself do not count as owners
		var account = Account(space, "owner");
		account.Node = null;
		session.Save(account);
		Assert.That(Nodes(space), Is.Empty);
		Assert.That(Accounts(space), Is.EqualTo(new[] { "owner" }));
	}

	/// <summary>A self-referencing object that never had an owner is removed by a full collection.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void SelfReferencingObjectWithoutAnOwnerIsCollected(TestTraits traits, Boundary boundary) {
		// A node that references only itself, beside a root that references nothing
		using var session = new Session(traits);
		var loop = NewNode(session.Space, "loop");
		loop.Next = loop;
		session.Save(loop, NewAccount(session.Space, "bystander"));
		session.Cross(boundary);

		// The node is not its own owner
		var space = session.Space;
		Assert.That(Nodes(space), Is.EqualTo(new[] { "loop" }));
		space.GarbageCollect();
		Assert.That(Nodes(space), Is.Empty);
		Assert.That(Accounts(space), Is.EqualTo(new[] { "bystander" }));
	}

	/// <summary>An object that one owner references twice stays until that owner has dropped both references.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void ObjectReferencedTwiceByOneOwnerStaysUntilBothReferencesGo(TestTraits traits, Boundary boundary) {
		// A node under a root references the same target through both of its references
		using var session = new Session(traits);
		var target = NewNode(session.Space, "target");
		var holder = NewNode(session.Space, "holder", target, target);
		session.Save(target, holder, NewAccount(session.Space, "owner", node: holder));
		session.Cross(boundary);

		// Dropping one of the two leaves the target with its owner
		var space = session.Space;
		holder = Account(space, "owner").Node;
		Assert.That(holder.Other, Is.SameAs(holder.Next));
		holder.Next = null;
		session.Save(holder);
		space.GarbageCollect();
		Assert.That(Nodes(space), Is.EqualTo(new[] { "holder", "target" }));
		Assert.That(holder.Other.Id, Is.EqualTo("target"));

		// Dropping the other removes it
		holder.Other = null;
		session.Save(holder);
		Assert.That(Nodes(space), Is.EqualTo(new[] { "holder" }));
	}

	/// <summary>An object that a root reaches along two paths stays while one path is left, and goes when both are cut.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void ObjectReachedAlongTwoPathsStaysUntilBothAreCut(TestTraits traits, Boundary boundary) {
		// A root over a diamond, where the top node reaches the bottom node through a left and a right node
		using var session = new Session(traits);
		var bottom = NewNode(session.Space, "bottom");
		var left = NewNode(session.Space, "left", bottom);
		var right = NewNode(session.Space, "right", bottom);
		var top = NewNode(session.Space, "top", left, right);
		session.Save(bottom, left, right, top, NewAccount(session.Space, "owner", node: top));
		session.Cross(boundary);

		// Cutting the left path leaves the bottom node to the right path
		var space = session.Space;
		top = Account(space, "owner").Node;
		Assert.That(top.Next.Next, Is.SameAs(top.Other.Next));
		top.Next.Next = null;
		session.Save(top.Next);
		Assert.That(Nodes(space), Is.EqualTo(new[] { "bottom", "left", "right", "top" }));

		// Cutting the right path removes it, and deleting the root removes the rest of the diamond
		top.Other.Next = null;
		session.Save(top.Other);
		Assert.That(Nodes(space), Is.EqualTo(new[] { "left", "right", "top" }));
		session.Delete(Account(space, "owner"));
		Assert.That(Nodes(space), Is.Empty);
	}

	/// <summary>
	/// Overlapping cycles are stored through their owner alone and read back as the same graph. They stay while a root reaches them
	/// and are freed by a full collection once none does.
	/// </summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void OverlappingCyclesStayWhileARootReachesThemAndGoWithAFullCollection(TestTraits traits, Boundary boundary) {
		// Only the roots are saved, which stores every node of the tangle that one of them leads to
		using var session = new Session(traits);
		session.Save(NewAccount(session.Space, "owner", node: NewTangle(session.Space)), NewAccount(session.Space, "bystander"));
		session.Cross(boundary);

		// A full collection keeps all four nodes, and every reference leads to the one object it named
		var space = session.Space;
		space.GarbageCollect();
		Assert.That(Nodes(space), Is.EqualTo(new[] { "a", "b", "c", "d" }));
		var a = Account(space, "owner").Node;
		var b = a.Next;
		var c = b.Next;
		var d = b.Other;
		Assert.That(new[] { a.Id, b.Id, c.Id, d.Id }, Is.EqualTo(new[] { "a", "b", "c", "d" }));
		Assert.That(c.Next, Is.SameAs(a));
		Assert.That(c.Other, Is.SameAs(c));
		Assert.That(d.Next, Is.SameAs(b));
		Assert.That(d.Other, Is.SameAs(a));

		// The root lets go. Every node still has an owner inside the tangle, so nothing goes before the full collection
		var account = Account(space, "owner");
		account.Node = null;
		session.Save(account);
		Assert.That(Nodes(space), Is.EqualTo(new[] { "a", "b", "c", "d" }));
		space.GarbageCollect();
		Assert.That(Nodes(space), Is.Empty);
		Assert.That(Accounts(space), Is.EqualTo(new[] { "bystander", "owner" }));
	}

	/// <summary>Cutting overlapping cycles from the inside removes the nodes that lost their last owner and keeps what a root still reaches.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void CuttingOverlappingCyclesKeepsWhatARootStillReaches(TestTraits traits, Boundary boundary) {
		// The nodes are saved one by one before their owner, starting with the node that leads to the others
		using var session = new Session(traits);
		var head = NewTangle(session.Space);
		session.Save(head, head.Next, head.Next.Next, head.Next.Other, NewAccount(session.Space, "owner", node: head));
		session.Cross(boundary);

		// b lets go of d, which has no other owner and goes at once together with its references to a and b
		var space = session.Space;
		var b = Account(space, "owner").Node.Next;
		b.Other = null;
		session.Save(b);
		Assert.That(Nodes(space), Is.EqualTo(new[] { "a", "b", "c" }));

		// b lets go of c, which is then referenced only by itself and goes too. The root still reaches a and b
		b.Next = null;
		session.Save(b);
		Assert.That(Nodes(space), Is.EqualTo(new[] { "a", "b" }));
		space.GarbageCollect();
		Assert.That(Nodes(space), Is.EqualTo(new[] { "a", "b" }));
		Assert.That(Account(space, "owner").Node.Next, Is.SameAs(b));

		// The rest goes with the root
		session.Delete(Account(space, "owner"));
		Assert.That(Nodes(space), Is.Empty);
	}

	#endregion

	#region Root Objects

	/// <summary>Root objects that reference themselves or each other are kept by every collection, and each goes only by its own delete.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void RootObjectsInCyclesGoOnlyByTheirOwnDelete(TestTraits traits, Boundary boundary) {
		// One root references itself, and two others reference each other
		using var session = new Session(traits);
		var alone = NewAccount(session.Space, "alone");
		alone.Partner = alone;
		var left = NewAccount(session.Space, "left");
		var right = NewAccount(session.Space, "right");
		left.Partner = right;
		right.Partner = left;
		session.Save(alone, left, right);
		session.Cross(boundary);

		// A full collection keeps all three with their references
		var space = session.Space;
		space.GarbageCollect();
		Assert.That(Accounts(space), Is.EqualTo(new[] { "alone", "left", "right" }));
		Assert.That(Account(space, "alone").Partner, Is.SameAs(Account(space, "alone")));
		Assert.That(Account(space, "left").Partner.Partner, Is.SameAs(Account(space, "left")));

		// Deleting one root of the pair leaves the other, which no collection removes and which then references nothing
		session.Delete(Account(space, "left"));
		space.GarbageCollect();
		Assert.That(Accounts(space), Is.EqualTo(new[] { "alone", "right" }));
		session.Cross(Boundary.Reopen);
		session.Space.GarbageCollect();
		Assert.That(Accounts(session.Space), Is.EqualTo(new[] { "alone", "right" }));
		Assert.That(Account(session.Space, "right").Partner, Is.Null);
		Assert.That(Account(session.Space, "alone").Partner, Is.SameAs(Account(session.Space, "alone")));
	}

	/// <summary>A root that only unreachable objects reference stays when a full collection removes those objects.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void RootReferencedOnlyByGarbageSurvivesItsCollection(TestTraits traits, Boundary boundary) {
		// Two nodes reference each other and a root, and no root references either node
		using var session = new Session(traits);
		var account = NewAccount(session.Space, "owner");
		var first = NewNode(session.Space, "first");
		var second = NewNode(session.Space, "second", first);
		first.Next = second;
		first.Owner = account;
		second.Owner = account;
		session.Save(account, first, second);
		session.Cross(boundary);

		// The full collection removes the two nodes and leaves the root, with nothing of the nodes left in either index
		var space = session.Space;
		space.GarbageCollect();
		Assert.That(Nodes(space), Is.Empty);
		Assert.That(Accounts(space), Is.EqualTo(new[] { "owner" }));
		Assert.That((ObjectSpaceReferenceIndex)space.Streams.Attachments["OutReferences"], Is.Empty);
		Assert.That((ObjectSpaceReferenceIndex)space.Streams.Attachments["InReferences"], Is.Empty);

		// The root is still there in a later session
		session.Cross(Boundary.Reopen);
		session.Space.GarbageCollect();
		Assert.That(Accounts(session.Space), Is.EqualTo(new[] { "owner" }));
	}

	/// <summary>A root goes by its own delete together with the objects it owned, although those objects reference the root.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void DeletingARootRemovesTheObjectsThatReferenceItBack(TestTraits traits, Boundary boundary) {
		// Two roots each own a chain of two nodes, and every node references its root. Only the roots are saved
		using var session = new Session(traits);
		foreach (var name in new[] { "kept", "deleted" }) {
			var account = NewAccount(session.Space, name);
			account.Node = NewNode(session.Space, name + "-head", NewNode(session.Space, name + "-tail"));
			account.Node.Owner = account;
			account.Node.Next.Owner = account;
			session.Save(account);
		}
		session.Cross(boundary);

		// A full collection removes nothing, since each root keeps its nodes and no collection removes a root
		var space = session.Space;
		space.GarbageCollect();
		Assert.That(Accounts(space), Is.EqualTo(new[] { "deleted", "kept" }));
		Assert.That(Nodes(space), Is.EqualTo(new[] { "deleted-head", "deleted-tail", "kept-head", "kept-tail" }));
		Assert.That(Account(space, "kept").Node.Next.Owner, Is.SameAs(Account(space, "kept")));

		// The delete of one root takes its nodes with it and leaves the other root with its nodes
		session.Delete(Account(space, "deleted"));
		Assert.That(Accounts(space), Is.EqualTo(new[] { "kept" }));
		Assert.That(Nodes(space), Is.EqualTo(new[] { "kept-head", "kept-tail" }));

		// The indexes hold the four references of the remaining graph and nothing of the deleted one
		var outReferences = (ObjectSpaceReferenceIndex)space.Streams.Attachments["OutReferences"];
		var inReferences = (ObjectSpaceReferenceIndex)space.Streams.Attachments["InReferences"];
		var stored = outReferences.SelectMany(row => row.Select(target => (row.Key, target))).ToArray();
		Assert.That(stored, Has.Length.EqualTo(4));
		Assert.That(inReferences.SelectMany(row => row.Select(source => (source, row.Key))), Is.EquivalentTo(stored));
	}

	/// <summary>Deleting an object that others still reference clears their stored pointers, so none names a slot that a new object may take.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void DeletingAReferencedObjectClearsTheStoredPointersToIt(TestTraits traits, Boundary boundary) {
		// Two roots reference one identity, and the first also references a third root
		using var session = new Session(traits);
		var identity = NewIdentity(session.Space, "doomed");
		var partner = NewAccount(session.Space, "partner");
		var first = NewAccount(session.Space, "first", identity);
		first.Partner = partner;
		session.Save(identity, partner, first, NewAccount(session.Space, "second", identity));
		session.Cross(boundary);

		// The identity and the third root are deleted while their owners still reference them, and new objects take the freed slots
		var space = session.Space;
		session.Delete(space.GetAll<GCIdentity>().Single(), Account(space, "partner"));
		session.Save(NewIdentity(space, "newcomer"), NewAccount(space, "stranger"));
		session.Cross(Boundary.Reopen);

		// No owner points at the new objects, so the new identity has no owner and the new root is nobody's partner
		space = session.Space;
		Assert.That(Account(space, "first").Identity, Is.Null);
		Assert.That(Account(space, "first").Partner, Is.Null);
		Assert.That(Account(space, "second").Identity, Is.Null);
		space.GarbageCollect();
		Assert.That(Identities(space), Is.Empty);
		Assert.That(Accounts(space), Is.EqualTo(new[] { "first", "second", "stranger" }));
		Assert.That((ObjectSpaceReferenceIndex)space.Streams.Attachments["OutReferences"], Is.Empty);
		Assert.That((ObjectSpaceReferenceIndex)space.Streams.Attachments["InReferences"], Is.Empty);
	}

	/// <summary>An object in memory that still references a deleted object is refused by a save until it lets go of that object.</summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.AllTestCases))]
	public void AnObjectThatStillReferencesADeletedOneIsNotSaved(TestTraits traits) {
		// A root references an identity, which is deleted while the root is in memory
		using var session = new Session(traits);
		var account = NewAccount(session.Space, "owner", NewIdentity(session.Space, "deleted"));
		session.Save(account.Identity, account);
		session.Delete(account.Identity);

		// The stored root no longer points at the identity, but the object in memory does, and saving it is refused
		account.Note = "changed";
		Assert.That(() => session.Save(account), Throws.InvalidOperationException);

		// Once it lets go it is saved
		account.Identity = null;
		session.Save(account);
		session.Cross(Boundary.Reopen);
		Assert.That(Account(session.Space, "owner").Note, Is.EqualTo("changed"));
		Assert.That(Account(session.Space, "owner").Identity, Is.Null);
		Assert.That(Identities(session.Space), Is.Empty);
	}

	#endregion

	#region Recycled Slots

	/// <summary>Collection reaches an object whose slot number is not below the count of live objects, which holes below it cause.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void RecycledSlotsDoNotHideAnObjectFromCollection(TestTraits traits, Boundary boundary) {
		// Three identities in slots 0, 1 and 2 with an owner each, then the first owner goes and frees slot 0
		using var session = new Session(traits);
		var owners = new[] { "zero", "one", "two" }
			.Select(name => NewAccount(session.Space, name, NewIdentity(session.Space, name + "-identity")))
			.ToArray();
		foreach (var owner in owners)
			session.Save(owner.Identity, owner);
		session.Delete(owners[0]);
		session.Cross(boundary);

		// The identity in slot 2 goes with its owner, although only two identities are live
		var space = session.Space;
		Assert.That(Identities(space), Is.EqualTo(new[] { "one-identity", "two-identity" }));
		session.Delete(Account(space, "two"));
		Assert.That(Identities(space), Is.EqualTo(new[] { "one-identity" }));

		// A new identity takes a recycled slot, stays through a full collection and goes with its owner
		var replacement = NewAccount(space, "three", NewIdentity(space, "three-identity"));
		session.Save(replacement.Identity, replacement);
		space.GarbageCollect();
		Assert.That(Identities(space), Is.EqualTo(new[] { "one-identity", "three-identity" }));
		session.Delete(replacement);
		Assert.That(Identities(space), Is.EqualTo(new[] { "one-identity" }));
	}

	/// <summary>A full collection examines every slot of a dimension, including those above a recycled one.</summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.AllTestCases))]
	public void FullCollectionReachesObjectsAboveARecycledSlot(TestTraits traits) {
		// Three identities that nothing references, then an explicit delete frees the lowest slot
		using var session = new Session(traits);
		var space = session.Space;
		var identities = new[] { "zero", "one", "two" }.Select(key => NewIdentity(space, key)).ToArray();
		session.Save(identities);
		session.Delete(identities[0]);

		// The last identity sits in slot 2 while the live count is 2
		space.GarbageCollect();
		Assert.That(Identities(space), Is.Empty);
	}

	#endregion

	#region Unsaved Targets

	/// <summary>An owner saved before the object it references still points at that object once both are stored.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void OwnerSavedBeforeItsTargetPointsAtTheSlotTheTargetReceives(TestTraits traits, Boundary boundary) {
		// A recycled slot, so the new identity is stored at another slot than the number it was given when created
		using var session = new Session(traits);
		var placeholder = NewIdentity(session.Space, "placeholder");
		session.Save(placeholder);
		session.Delete(placeholder);

		// The owner is created and saved first
		var account = NewAccount(session.Space, "owner");
		account.Identity = NewIdentity(session.Space, "late");
		session.Save(account, account.Identity);
		session.Cross(boundary);

		// The stored pointer and the index rows name the identity's slot
		var space = session.Space;
		Assert.That(Account(space, "owner").Identity.Key, Is.EqualTo("late"));
		space.GarbageCollect();
		Assert.That(Identities(space), Is.EqualTo(new[] { "late" }));
		session.Delete(Account(space, "owner"));
		Assert.That(Identities(space), Is.Empty);
	}

	/// <summary>Saving an owner stores the unsaved objects it references, including a cycle of them, with pointers that hold.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void SavingAnOwnerStoresTheUnsavedCycleItReferences(TestTraits traits, Boundary boundary) {
		// A recycled slot in the node dimension
		using var session = new Session(traits);
		var placeholder = NewNode(session.Space, "placeholder");
		session.Save(placeholder);
		session.Delete(placeholder);

		// Only the owner is saved, and neither node of the cycle has a slot before that
		var account = NewAccount(session.Space, "owner");
		var first = NewNode(session.Space, "first");
		var second = NewNode(session.Space, "second", first);
		first.Next = second;
		account.Node = first;
		session.Save(account);
		session.Cross(boundary);

		// Both nodes are stored and each pointer of the cycle resolves
		var space = session.Space;
		var head = Account(space, "owner").Node;
		Assert.That(head.Id, Is.EqualTo("first"));
		Assert.That(head.Next.Id, Is.EqualTo("second"));
		Assert.That(head.Next.Next, Is.SameAs(head));
		space.GarbageCollect();
		Assert.That(Nodes(space), Is.EqualTo(new[] { "first", "second" }));

		// The cycle is unreachable once its owner is gone
		session.Delete(Account(space, "owner"));
		space.GarbageCollect();
		Assert.That(Nodes(space), Is.Empty);
	}

	#endregion

	#region Autosave

	/// <summary>A flush does not store an object again that the same flush collected.</summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.PersistentIgnorantTestCases))]
	public void FlushDoesNotBringACollectedObjectBack(TestTraits traits) {
		// The owner is tracked before its identity, so a flush saves the owner first
		using var session = new Session(traits);
		var space = session.Space;
		var account = NewAccount(space, "owner");
		var identity = NewIdentity(space, "identity");
		account.Identity = identity;
		session.Save(account, identity);

		// The owner lets go of the identity while the identity itself is changed as well
		account.Identity = null;
		session.Save(account, identity);
		Assert.That(Identities(space), Is.Empty);
		Assert.That(space.Count<GCIdentity>(), Is.Zero);
	}

	/// <summary>With autosave a delete collects nothing before the flush, so an object that a modified owner has taken over is kept.</summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.PersistentIgnorantTestCases))]
	public void DeleteLeavesCollectionToTheFlush(TestTraits traits) {
		// One identity with an owner, beside a root without one
		using var session = new Session(traits);
		var space = session.Space;
		var identity = NewIdentity(space, "taken-over");
		var from = NewAccount(space, "from", identity);
		var to = NewAccount(space, "to");
		session.Save(identity, from, to);

		// The other root takes the identity in memory only, then its stored owner is deleted and the flush follows
		to.Identity = identity;
		to.Dirty = true;
		session.Delete(from);
		Assert.That(Identities(space), Is.EqualTo(new[] { "taken-over" }));
		Assert.That(Account(space, "to").Identity, Is.SameAs(identity));
	}

	/// <summary>
	/// With autosave, an object that is deleted while it waits to be judged is forgotten, so a new object that takes its slot is
	/// not judged in its place.
	/// </summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.PersistentIgnorantTestCases))]
	public void ANewObjectInAFreedSlotIsNotJudgedForItsPredecessor(TestTraits traits) {
		// An identity with one owner
		using var session = new Session(traits);
		var space = session.Space;
		var identity = NewIdentity(space, "predecessor");
		var account = NewAccount(space, "owner", identity);
		session.Save(identity, account);

		// The owner lets go in a save without a flush, which leaves the identity waiting to be judged, and it is then deleted by hand
		account.Identity = null;
		space.Save(account);
		space.Delete(identity);

		// A new identity takes the freed slot before the flush. It was never referenced, so only a full collection may remove it
		space.Save(NewIdentity(space, "successor"));
		space.Flush();
		Assert.That(Identities(space), Is.EqualTo(new[] { "successor" }));
	}

	/// <summary>A full collection stores modified objects first, so a reference that exists only in memory keeps its target.</summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.PersistentIgnorantTestCases))]
	public void FullCollectionStoresModifiedObjectsFirst(TestTraits traits) {
		// An identity is stored before any owner references it
		using var session = new Session(traits);
		var space = session.Space;
		var identity = NewIdentity(space, "late-owner");
		var account = NewAccount(space, "owner");
		session.Save(identity, account);

		// The owner takes the identity without a flush, and the collection that follows must see that reference
		account.Identity = identity;
		account.Dirty = true;
		space.GarbageCollect();
		Assert.That(Identities(space), Is.EqualTo(new[] { "late-owner" }));
		Assert.That(Account(space, "owner").Identity, Is.SameAs(identity));
	}

	#endregion

	#region Reference Indexes

	/// <summary>The space's own container stores each reference twice, under its source in one index and under its target in the other.</summary>
	[Test]
	[TestCaseSource(nameof(BoundaryCases))]
	public void ReferenceIndexesHoldEachReferenceInBothDirections(TestTraits traits, Boundary boundary) {
		// Two accounts share an identity, and the first also heads a chain of two nodes
		using var session = new Session(traits);
		var identity = NewIdentity(session.Space, "shared");
		var chainTail = NewNode(session.Space, "tail");
		var chainHead = NewNode(session.Space, "head", chainTail);
		session.Save(identity, chainTail, chainHead, NewAccount(session.Space, "first", identity, chainHead), NewAccount(session.Space, "second", identity));
		session.Cross(boundary);

		// Accounts are dimension 0, identities 1 and nodes 2, and no slot of this space has been recycled
		var space = session.Space;
		var first = Reference<GCAccount>(space, 0, account => account.Name == "first");
		var second = Reference<GCAccount>(space, 0, account => account.Name == "second");
		var shared = Reference<GCIdentity>(space, 1, item => item.Key == "shared");
		var head = Reference<GCNode>(space, 2, node => node.Id == "head");
		var tail = Reference<GCNode>(space, 2, node => node.Id == "tail");

		// Both indexes are attachments of the container that holds the dimensions, and the space has no other of their type.
		// OutReferences is keyed by the source of a reference and InReferences by its target
		var attachments = space.Streams.Attachments;
		Assert.That(attachments.Values.OfType<ObjectSpaceReferenceIndex>().Count(), Is.EqualTo(2));
		var outReferences = (ObjectSpaceReferenceIndex)attachments["OutReferences"];
		var inReferences = (ObjectSpaceReferenceIndex)attachments["InReferences"];
		var expected = new[] { (first, shared), (first, head), (second, shared), (head, tail) };
		Assert.That(outReferences.SelectMany(row => row.Select(target => (row.Key, target))), Is.EquivalentTo(expected));
		Assert.That(inReferences.SelectMany(row => row.Select(source => (source, row.Key))), Is.EquivalentTo(expected));

		// A delete and the collection it causes remove their rows from both
		session.Delete(Account(space, "first"));
		expected = new[] { (second, shared) };
		Assert.That(outReferences.SelectMany(row => row.Select(target => (row.Key, target))), Is.EquivalentTo(expected));
		Assert.That(inReferences.SelectMany(row => row.Select(source => (source, row.Key))), Is.EquivalentTo(expected));
	}

	/// <summary>A full collection works from the stored indexes alone, on objects the space has not loaded.</summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.AllTestCases))]
	public void FullCollectionRemovesAnUnreachableCycleThatWasNeverLoaded(TestTraits traits) {
		// A cycle of two nodes loses its owner, and each node still has the other as its owner
		using var session = new Session(traits);
		var first = NewNode(session.Space, "first");
		var second = NewNode(session.Space, "second", first);
		first.Next = second;
		var owner = NewAccount(session.Space, "owner", node: first);
		var keeper = NewAccount(session.Space, "keeper", node: NewNode(session.Space, "kept"));
		session.Save(first, second, owner, keeper.Node, keeper);
		session.Delete(owner);
		Assert.That(Nodes(session.Space), Is.EqualTo(new[] { "first", "kept", "second" }));
		session.Cross(Boundary.Reopen);

		// Nothing is tracked after the reopen, and no object is read before the collection
		session.Space.GarbageCollect();
		Assert.That(session.Space.Count<GCNode>(), Is.EqualTo(1));
		Assert.That(Nodes(session.Space), Is.EqualTo(new[] { "kept" }));
		Assert.That(Account(session.Space, "keeper").Node.Id, Is.EqualTo("kept"));
	}

	/// <summary>Clearing the space clears its indexes, so objects that take the freed slots inherit no references.</summary>
	[Test]
	[TestCaseSource(typeof(TestsHelper), nameof(TestsHelper.AllTestCases))]
	public void ClearingTheSpaceForgetsItsReferences(TestTraits traits) {
		// The account in slot 0 references the identity in slot 0, then everything is cleared
		using var session = new Session(traits);
		var account = NewAccount(session.Space, "owner", NewIdentity(session.Space, "identity"));
		session.Save(account.Identity, account);
		session.Space.Clear("I CONSENT TO CLEAR ALL DATA");

		// The new account in slot 0 references nothing, and a row left behind would make its save drop the identity in slot 0
		var space = session.Space;
		var fresh = NewIdentity(space, "fresh");
		var idle = NewAccount(space, "idle");
		var holder = NewAccount(space, "holder", fresh);
		session.Save(fresh, idle, holder);
		space.GarbageCollect();
		Assert.That(Identities(space), Is.EqualTo(new[] { "fresh" }));
		Assert.That(Account(space, "holder").Identity.Key, Is.EqualTo("fresh"));

		// A row left behind in the other index would keep the identity after its only owner lets go of it
		holder.Identity = null;
		session.Save(holder);
		Assert.That(Identities(space), Is.Empty);
	}

	/// <summary>Each index stores the nodes that its tree freed, so new references take those nodes and neither tree grows.</summary>
	[Test]
	[TestCase(TestTraits.MemoryMapped, Boundary.None)]
	[TestCase(TestTraits.MemoryMapped, Boundary.Reopen)]
	[TestCase(TestTraits.FileMapped, Boundary.Reopen)]
	[TestCase(TestTraits.FileMapped, Boundary.Rollback)]
	[TestCase(TestTraits.FileMapped | TestTraits.Merklized, Boundary.Reopen)]
	public void ReferenceIndexesUseFreedNodesAgain(TestTraits traits, Boundary boundary) {
		// A thousand owned identities take several nodes in each index, and the deletes free most of them again
		using var session = new Session(traits);
		SaveOwners(session.Space, "early", 1000);
		foreach (var account in session.Space.GetAll<GCAccount>().Skip(5).ToArray())
			session.Space.Delete(account);
		Assert.That(session.Space.Count<GCIdentity>(), Is.EqualTo(5));
		var lengths = ReferenceTreeLengths(session.Space);
		session.Cross(boundary);

		// Half as many new owners need fewer nodes than were freed
		var space = session.Space;
		SaveOwners(space, "late", 500);
		Assert.That(space.Count<GCIdentity>(), Is.EqualTo(505));
		Assert.That(ReferenceTreeLengths(space), Is.EqualTo(lengths), "New nodes must come from the freed ones");

		// Both trees are well formed and hold one reference for each owner
		using var access = space.EnterAccessScope();
		foreach (var name in new[] { "OutReferences [BTree Lookup]", "InReferences [BTree Lookup]" }) {
			var lookup = (BTreeLookupStorageAttachment<ObjectSpaceObjectReference, ObjectSpaceObjectReference>)space.Streams.Attachments[name];
			Assert.That(lookup.Validate(out var error), Is.True, error);
			Assert.That(lookup.TotalCount, Is.EqualTo(505));
		}
	}

	/// <summary>Each index takes a reserved stream for its free list and one for its tree, after the stream of the spatial Merkle tree.</summary>
	[Test]
	[TestCase(TestTraits.MemoryMapped, 0)]
	[TestCase(TestTraits.MemoryMapped | TestTraits.Merklized, 1)]
	public void ReferenceIndexesStoreTheirFreeListsBeforeTheirTrees(TestTraits traits, int firstStream) {
		// Storage finds a stream by its position, so the order is part of the format
		using var session = new Session(traits);
		var streams = session.Space.Streams;
		var children = streams.Attachments.Values.OfType<ClusteredStreamsAttachmentBase>().Where(attachment => attachment.AttachmentID.EndsWith(']')).ToArray();
		Assert.That(
			children.Select(attachment => attachment.AttachmentID),
			Is.EqualTo(new[] { "OutReferences [Free List]", "OutReferences [BTree Lookup]", "InReferences [Free List]", "InReferences [BTree Lookup]" })
		);
		Assert.That(children.Select(attachment => attachment.BaseReservedStreamIndex), Is.EqualTo(Enumerable.Range(firstStream, 4)));
		Assert.That(streams.Header.ReservedStreams, Is.EqualTo(firstStream + 4));
	}

	/// <summary>The trees of the reference indexes keep their type and order, which storage does not record.</summary>
	[Test]
	public void ReferenceIndexesKeepTheirNodeLayout() {
		// One stored reference gives each tree its header and one node. A node of a B+ tree of order 256 has 17 bytes of fields, 256
		// entries of 24 bytes and 257 child numbers of 8 bytes
		using var session = new Session(TestTraits.MemoryMapped);
		SaveOwners(session.Space, "account", 1);
		const long length = 32 + 17 + 256 * 24 + 257 * 8;
		Assert.That(ReferenceTreeLengths(session.Space), Is.EqualTo(new[] { length, length }), "Another type or order misreads the trees of stored spaces");
	}

	/// <summary>A container that reserves no streams for the indexes, or none for their free lists, is refused and not misread.</summary>
	[Test]
	[TestCase(0)]
	[TestCase(2)]
	public void StorageWithoutReservedStreamsForTheIndexesIsRefused(int reservedStreams) {
		// The space is built over a container that reserves too few
		using var stream = new MemoryStream();
		var streams = new ClusteredStreams(stream, Sphere10FrameworkDefaults.MemoryObjectSpaceClusterSize, Sphere10FrameworkDefaults.MemoryObjectSpaceContainerPolicy, reservedStreams);
		var builder = new ObjectSpaceBuilder();
		builder
			.WithGarbageCollection()
			.AddDimension<GCAccount>()
				.Done()
			.AddDimension<GCIdentity>()
				.Done()
			.AddDimension<GCNode>()
				.Done();
		using var space = builder.Build(streams);
		space.FlushOnDispose = false;
		Assert.That(() => space.Load(), Throws.TypeOf<InvalidDataException>());
	}

	#endregion

	#region Auxiliary methods

	/// <summary>Returns the stored reference of the object that <paramref name="match"/> selects, in a dimension without recycled slots.</summary>
	private static ObjectSpaceObjectReference Reference<TItem>(ObjectSpace space, short dimension, Predicate<TItem> match)
		=> new(dimension, Array.FindIndex(space.GetAll<TItem>().ToArray(), match));

	/// <summary>Creates an unsaved account that the space tracks, optionally referencing an identity and a node.</summary>
	private static GCAccount NewAccount(ObjectSpace space, string name, GCIdentity identity = null, GCNode node = null) {
		// The space gives the object its place before any field is set
		var account = space.New<GCAccount>();
		account.Name = name;
		account.Identity = identity;
		account.Node = node;
		return account;
	}

	/// <summary>Creates an unsaved identity that the space tracks.</summary>
	private static GCIdentity NewIdentity(ObjectSpace space, string key) {
		// The space gives the object its place before any field is set
		var identity = space.New<GCIdentity>();
		identity.Key = key;
		return identity;
	}

	/// <summary>Creates an unsaved node that the space tracks, optionally pointing at one or two other nodes.</summary>
	private static GCNode NewNode(ObjectSpace space, string id, GCNode next = null, GCNode other = null) {
		// The space gives the object its place before any field is set
		var node = space.New<GCNode>();
		node.Id = id;
		node.Next = next;
		node.Other = other;
		return node;
	}

	/// <summary>Saves accounts with one identity each, which puts one row for each account into both reference indexes.</summary>
	private static void SaveOwners(ObjectSpace space, string prefix, int count) {
		// The identity is stored by the save of its account
		for (var i = 0; i < count; i++)
			space.Save(NewAccount(space, $"{prefix} {i}", NewIdentity(space, $"{prefix} {i}")));
	}

	/// <summary>Returns the lengths of the streams that hold the trees of the two reference indexes.</summary>
	private static long[] ReferenceTreeLengths(ObjectSpace space) {
		// The trees are the attachments of their type in the container of the space
		using var access = space.EnterAccessScope();
		return space
			.Streams
			.Attachments
			.Values
			.OfType<BTreeLookupStorageAttachment<ObjectSpaceObjectReference, ObjectSpaceObjectReference>>()
			.Select(lookup => space.Streams.GetStreamDescriptor(lookup.BaseReservedStreamIndex).Size)
			.ToArray();
	}

	/// <summary>Creates four unsaved nodes that reference each other in overlapping cycles, and returns the node that leads to all of them.</summary>
	private static GCNode NewTangle(ObjectSpace space) {
		// a, b and c form a cycle. b and d form a second cycle that shares b, c also references itself, and d leads back to a as well
		var a = NewNode(space, "a");
		var b = NewNode(space, "b");
		var c = NewNode(space, "c", a);
		var d = NewNode(space, "d", b, a);
		a.Next = b;
		b.Next = c;
		b.Other = d;
		c.Other = c;
		return a;
	}

	/// <summary>Returns the saved account with the given name, read from storage unless the space already tracks it.</summary>
	private static GCAccount Account(ObjectSpace space, string name)
		=> space.GetAll<GCAccount>().Single(account => account.Name == name);

	/// <summary>Returns the names of the saved accounts in order.</summary>
	private static string[] Accounts(ObjectSpace space)
		=> space.GetAll<GCAccount>().Select(account => account.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();

	/// <summary>Returns the keys of the saved identities in order.</summary>
	private static string[] Identities(ObjectSpace space)
		=> space.GetAll<GCIdentity>().Select(identity => identity.Key).OrderBy(key => key, StringComparer.Ordinal).ToArray();

	/// <summary>Returns the ids of the saved nodes in order.</summary>
	private static string[] Nodes(ObjectSpace space)
		=> space.GetAll<GCNode>().Select(node => node.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();

	#endregion

	#region Inner Types

	/// <summary>What a test does between building its objects and acting on them.</summary>
	public enum Boundary {
		/// <summary>Nothing, so every object is still tracked.</summary>
		None,

		/// <summary>The space is committed or flushed, closed, and opened again over the same storage.</summary>
		Reopen,

		/// <summary>The file is committed, then emptied without a commit and rolled back.</summary>
		Rollback
	}

	/// <summary>
	/// A garbage-collected space over storage that outlives it, so that a test can reopen the space or roll its file back and continue.
	/// </summary>
	private sealed class Session : IDisposable {
		private readonly TestTraits _traits;
		private readonly Dictionary<string, object> _activationArgs;
		private readonly Disposables _storage;

		/// <summary>Creates the storage that <paramref name="traits"/> selects and opens an empty space over it.</summary>
		public Session(TestTraits traits) {
			// The session owns the storage, because the helper releases only storage it created itself
			_traits = traits;
			_storage = new Disposables();
			_activationArgs = new Dictionary<string, object>();
			if (traits.HasFlag(TestTraits.FileMapped)) {
				var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
				_storage.Add(Tools.Scope.DeleteDirOnDispose(folder));
				_activationArgs["folder"] = folder;
			} else {
				var stream = new MemoryStream();
				_storage.Add(stream);
				_activationArgs["stream"] = stream;
			}
			Space = Open();
		}

		/// <summary>The space that is open now. <see cref="Cross"/> replaces it when it reopens the storage.</summary>
		public ObjectSpace Space { get; private set; }

		/// <summary>
		/// Stores changed objects the way the space is configured. Without autosave each is saved in the order given. With autosave
		/// they are marked as changed and one flush saves them in the order the space tracks them.
		/// </summary>
		public void Save(params object[] items) {
			// An explicit caller decides the order
			if (!Space.AutoSave) {
				foreach (var item in items)
					Space.Save(item);
				return;
			}

			// A flush finds the objects by their changed mark
			foreach (var item in items)
				Space.Definition.Dimensions.Single(dimension => dimension.ObjectType == item.GetType()).ChangeTracker.SetChanged(item, true);
			Space.Flush();
		}

		/// <summary>
		/// Deletes objects the way the space is configured. Without autosave each delete collects what it orphans at once. With
		/// autosave that collection belongs to the flush, which follows the deletes here.
		/// </summary>
		public void Delete(params object[] items) {
			// The deletes come first, in the order given
			foreach (var item in items)
				Space.Delete(item);
			if (Space.AutoSave)
				Space.Flush();
		}

		/// <summary>Takes the space across <paramref name="boundary"/>. Objects fetched before the call belong to the state before it.</summary>
		public void Cross(Boundary boundary) {
			// A file keeps only what was committed, and a memory space writes its pending changes when it is disposed
			if (boundary != Boundary.None && Space is FileObjectSpace file)
				file.Commit();
			switch (boundary) {
				case Boundary.Reopen:
					Space.Dispose();
					Space = Open();
					break;
				case Boundary.Rollback:
					// Everything is removed without a commit, so the rollback has objects and index rows to bring back
					foreach (var account in Space.GetAll<GCAccount>())
						Space.Delete(account);
					Space.GarbageCollect();
					((FileObjectSpace)Space).Rollback();
					break;
			}
		}

		/// <summary>Closes the space, then releases the storage it borrowed.</summary>
		public void Dispose() {
			// The space must close before its file or stream goes
			Space.Dispose();
			_storage.Dispose();
		}

		/// <summary>Opens a garbage-collected space over the session's storage, with accounts as the root dimension.</summary>
		private ObjectSpace Open() {
			// The helper adds the storage, autosave and Merkle choices of the traits
			var builder = new ObjectSpaceBuilder();
			builder
				.AutoLoad()
				.WithGarbageCollection()
				.AddDimension<GCAccount>()
					.WithChangeTrackingVia(x => x.Dirty)
					.UsingEqualityComparer(EqualityComparerBuilder.For<GCAccount>().By(x => x.Name))
					.Done()
				.AddDimension<GCIdentity>()
					.WithChangeTrackingVia(x => x.Dirty)
					.UsingEqualityComparer(EqualityComparerBuilder.For<GCIdentity>().By(x => x.Key))
					.Done()
				.AddDimension<GCNode>()
					.WithChangeTrackingVia(x => x.Dirty)
					.UsingEqualityComparer(EqualityComparerBuilder.For<GCNode>().By(x => x.Id))
					.Done();
			return TestsHelper.BuildObjectSpace(builder, _traits, _activationArgs);
		}
	}

	#endregion
}
