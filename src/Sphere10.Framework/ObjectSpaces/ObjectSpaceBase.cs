// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;

namespace Sphere10.Framework;

/// <summary>
/// Core implementation of an object space that orchestrates clustered streams, dimensions, serializers, and indexes for persisted objects.
/// Supports optional garbage collection of non-root dimension objects, from two reference indexes that are stored in the space
/// and record every reference in both directions.
/// </summary>
/// <remarks>
/// The fields hold what the space keeps between operations. What one save or read needs while it runs, including the saves and
/// reads it leads to, lives in a <see cref="SaveOperation"/> or <see cref="ReadOperation"/> and in the serialization contexts of
/// the objects it writes or reads, which the space passes down to its dimensions.
/// </remarks>
public class ObjectSpace : SyncLoadableBase, ICriticalObject, IDisposable {

	/// <summary>The slot number in a pointer that names no object. It is written for a target that had no slot yet.</summary>
	private const long UnsavedObjectIndex = -1;

	protected readonly ClusteredStreams _streams;
	protected readonly DictionaryList<Type, Dimension> _dimensions;
	private readonly InstanceTracker _instanceTracker;
	private bool _loaded;
	private readonly int _defaultDimensionClusterSize;

	/// <summary>
	/// Set of all CLR types registered as dimensions, used by <see cref="ObjectSpaceReferenceSerializer{TItem}"/>
	/// to distinguish dimension objects (external references) from component objects (inline serialization).
	/// </summary>
	private readonly HashSet<Type> _dimensionTypes;

	/// <summary>
	/// Persisted out-refs index: maps each object's <see cref="ObjectSpaceObjectReference"/> to the
	/// dimension objects it references. Stored in a reserved stream within the top-level ClusteredStreams, so it follows
	/// the space's transaction and is found again when the space is reopened. The row of an object holds exactly the
	/// pointers in that object's stored bytes. Attached on load, null when GC is not enabled.
	/// </summary>
	private ObjectSpaceReferenceIndex _outReferences;

	/// <summary>
	/// Persisted in-refs index: maps each object's <see cref="ObjectSpaceObjectReference"/> to the
	/// dimension objects that reference it. The inverse of <see cref="_outReferences"/>, written together with it.
	/// A non-root object without a row = garbage. Attached on load, null when GC is not enabled.
	/// </summary>
	private ObjectSpaceReferenceIndex _inReferences;

	/// <summary>
	/// Objects that lost an owner. They are examined once the stored references are current, which is the end of a save or a
	/// delete, or the end of the flush when AutoSave is on. With AutoSave they therefore wait from one operation to the next, which
	/// is why they are kept here. An object that is deleted meanwhile is taken out, since its slot may go to a new object before the
	/// others are examined.
	/// </summary>
	private HashSet<ObjectSpaceObjectReference> _collectionCandidates;

	protected ObjectSpace(ClusteredStreams streams, ObjectSpaceDefinition objectSpaceDefinition, SerializerFactory serializerFactory, ComparerFactory comparerFactory, FileAccessMode accessMode = FileAccessMode.Default)
		: this(streams, objectSpaceDefinition, serializerFactory, comparerFactory, accessMode, Sphere10FrameworkDefaults.FileObjectSpaceDimensionClusterSize) {
	}

	/// <summary>Initializes one permanent storage owner with its supplied schema, factories and dimension allocation default.</summary>
	protected internal ObjectSpace(ClusteredStreams streams, ObjectSpaceDefinition objectSpaceDefinition, SerializerFactory serializerFactory, ComparerFactory comparerFactory, FileAccessMode accessMode, int defaultDimensionClusterSize) {
		Guard.ArgumentNotNull(streams, nameof(streams));
		Guard.ArgumentNotNull(objectSpaceDefinition, nameof(objectSpaceDefinition));
		Guard.ArgumentNotNull(serializerFactory, nameof(serializerFactory));
		Guard.ArgumentNotNull(comparerFactory, nameof(comparerFactory));
		objectSpaceDefinition.ResolveIndexBTreeSpecs();
		_streams = streams;
		Definition = objectSpaceDefinition;
		_defaultDimensionClusterSize = defaultDimensionClusterSize;
		Serializers = serializerFactory;
		Comparers = comparerFactory;
		_loaded = false;
		_dimensions = new DictionaryList<Type, Dimension>(TypeEquivalenceComparer.Instance, ReferenceEqualityComparer.Instance);
		_instanceTracker = new InstanceTracker();
		Disposables = new Disposables();
		FlushOnDispose = true;

		// Build the set of dimension types for external reference classification
		_dimensionTypes = new HashSet<Type>(
			objectSpaceDefinition.Dimensions.Select(d => d.ObjectType),
			TypeEquivalenceComparer.Instance
		);

		// The persisted ref indexes are attached during LoadInternal if GC is enabled
		_outReferences = null;
		_inReferences = null;
		_collectionCandidates = new HashSet<ObjectSpaceObjectReference>();
	}

	/// <summary>The current ObjectSpace behavior flags, shared with its definition.</summary>
	public ObjectSpaceTraits Traits {
		get => Definition.Traits;
		set => Definition.Traits = value;
	}

	/// <summary>Gets or changes the automatic-save trait without keeping a separate setting.</summary>
	public bool AutoSave {
		get => Traits.HasFlag(ObjectSpaceTraits.AutoSave);
		set => Traits = Traits.CopyAndSetFlags(ObjectSpaceTraits.AutoSave, value);
	}

	/// <summary>Gets or changes the garbage-collection trait.</summary>
	protected bool HasGarbageCollection {
		get => Traits.HasFlag(ObjectSpaceTraits.GarbageCollect);
		set => Traits = Traits.CopyAndSetFlags(ObjectSpaceTraits.GarbageCollect, value);
	}

	/// <summary>Whether a flush finds the objects to save by comparing each tracked object with its baseline.</summary>
	protected bool HasCompareAtFlush {
		get => Traits.HasFlag(ObjectSpaceTraits.CompareAtFlush);
	}

	/// <summary>Whether the definition requires metadata on the ObjectSpace and each dimension ObjectStream.</summary>
	protected bool HasMetaData {
		get => Traits.HasFlag(ObjectSpaceTraits.MetaData);
	}

	public override bool RequiresLoad => !_loaded || _streams.RequiresLoad;

	public ObjectSpaceDefinition Definition { get; }

	public SerializerFactory Serializers { get; }

	public ComparerFactory Comparers { get; }

	public ICriticalObject ParentCriticalObject { get => _streams.ParentCriticalObject; set => _streams.ParentCriticalObject = value; }

	public object Lock => _streams.Lock;

	public bool IsLocked => _streams.IsLocked;

	internal ClusteredStreams Streams => _streams;

	public IReadOnlyList<Dimension> Dimensions => _dimensions;

	public Disposables Disposables { get; }

	/// <summary>Controls flushing during normal disposal; failed construction disables it before cleanup.</summary>
	protected internal bool FlushOnDispose { get; set; }

	public AccessScope EnterAccessScope() => _streams.EnterAccessScope();

	/// <summary>
	/// Returns a materialized membership snapshot of saved, live objects in physical slot order, preserving tracked instance identity.
	/// New provisional objects are excluded until saved. Later membership changes do not alter the snapshot; its objects remain live instances.
	/// </summary>
	public IEnumerable<TItem> GetAll<TItem>() {
		using (EnterAccessScope()) {
			// Iterate physical slots because live Count excludes recycled objects.
			var dimension = GetDimension<TItem>();
			var items = new List<TItem>();
			for (var index = 0L; index < dimension.Container.ListCount; index++) {
				if (!dimension.Container.ObjectStream.IsReaped(index) && TryGet<TItem>(index, out var item))
					items.Add(item);
			}
			return items.ToArray();
		}
	}

	public TItem Get<TItem>(long index) {
		if (!TryGet<TItem>(index, out var item))
			throw new InvalidOperationException($"No {typeof(TItem).ToStringCS()} at index {index} found");
		return item;
	}

	public TItem Get<TItem, TMember>(Expression<Func<TItem, TMember>> memberExpression, TMember memberValue) {
		if (!TryGet(memberExpression, memberValue, out var item))
			throw new InvalidOperationException($"No {typeof(TItem).ToStringCS()} item found with member '{memberExpression.ToMember().Name}' matching '{memberValue}'");
		return item;
	}

	public bool TryGet<TItem>(long index, out TItem item) {
		using (EnterAccessScope()) {

			// First try return an already fetched instance
			if (_instanceTracker.TryGet(index, out item))
				return true;

			// Fallback: check by ObjectSpaceObjectReference ID (handles cross-type lookups)
			var dimIdx = GetDimensionIndex(typeof(TItem));
			var objRef = new ObjectSpaceObjectReference(dimIdx, index);
			if (_instanceTracker.TryResolveRef(objRef, out var cached)) {
				item = (TItem)cached;
				return true;
			}

			// Get underlying stream mapped collection
			var dimension = GetDimension<TItem>();

			// Range check
			if (0 > index || index >= dimension.Container.ListCount)  // we use ListCount since reaped objects are excluded in Count
				return false;

			// Reap check
			if (dimension.Container.ObjectStream.IsReaped(index))
				return false;

			// Retain one boxed instance for value types across all identity maps.
			item = (TItem)LoadAndTrack(objRef, null);

			return true;
		}
	}

	public bool TryGet<TItem, TMember>(Expression<Func<TItem, TMember>> memberExpression, TMember memberValue, out TItem item) {
		using (EnterAccessScope()) {


			// Get underlying stream mapped collection
			var dimension = GetDimension<TItem>();

			// Check provisional (unpersisted) objects first via O(N) scan
			var comparer = (IEqualityComparer<TMember>)Comparers.GetEqualityComparer(typeof(TMember));
			if (_instanceTracker.TryFindProvisional(memberExpression, memberValue, comparer, out item))
				return true;

			// Get index for member
			var index = dimension.Container.ObjectStream.GetUniqueIndexFor(memberExpression);

			// Find the item in the index
			if (!index.Values.TryGetValue(memberValue, out var itemIndex)) {
				item = default;
				return false;
			}

			// Get the item referenced by the index
			// NOTE: the item could be cached and contain an unsaved update to the member
			if (!TryGet(itemIndex, out item))
				throw new InvalidOperationException($"Index for {memberExpression.ToMember()} referenced a non-existent item at {itemIndex}");

			return true;
		}
	}

	public TItem New<TItem>() where TItem : new() {
		var instance = new TItem();
		AcceptNew(instance);
		return instance;
	}

	public int AcceptNew<TItem>(TItem item)
		=> AcceptNewInternal(typeof(TItem), item);

	public int AcceptNew(object item)
		=> AcceptNewInternal(item.GetType(), item);

	public long Count<TItem>() => CountInternal(typeof(TItem));

	public long Save<TItem>(TItem item) 
		=> SaveInternal(typeof(TItem), item);

	public long Save(object item) 
		=> SaveInternal(item.GetType(), item);

	public void Delete<TItem>(TItem item) 
		=> DeleteInternal(typeof(TItem), item);

	public void Delete(object item) 
		=> DeleteInternal(item.GetType(), item);

	/// <summary>
	/// Clears all data in the object space. This is a destructive operation and cannot be undone. Must pass <b>"I CONSENT TO CLEAR ALL DATA"</b> for execution.
	/// </summary>
	/// <param name="consentGuard">Must be: "I CONSENT TO CLEAR ALL DATA"</param>
	public void Clear(string consentGuard) {
		Guard.ArgumentNotNull(consentGuard, nameof(consentGuard));
		Guard.Argument(consentGuard == "I CONSENT TO CLEAR ALL DATA", nameof(consentGuard), "Consent guard not provided");
		using (EnterAccessScope()) {
			foreach(var dimension in Dimensions) {
				dimension.Container.Clear();
			}

			// Also clear the persisted ref indexes when GC is enabled, since they describe objects that no longer exist
			_outReferences?.Clear();
			_inReferences?.Clear();
			_collectionCandidates.Clear();
		}
		_instanceTracker.Clear();
	}

	/// <summary>
	/// Deletes every object that no root object keeps alive, directly or through other objects. It marks what the objects of root
	/// dimensions reach through the persisted out-refs and deletes every other object of a non-root dimension. It therefore also
	/// frees objects that only reference each other, which the collection on save and delete cannot, since each of them still has
	/// an in-ref. Root objects are never deleted here and go only by <see cref="Delete{TItem}"/>. With AutoSave on, modified
	/// objects are stored first. Does nothing when garbage collection is not enabled.
	/// </summary>
	/// <remarks>
	/// This is the safety net and consistency check. The primary GC mechanism is the collection in <see cref="SaveInternal"/> and
	/// <see cref="DeleteInternal"/>, which reads in-refs and out-refs rows only. This method reads all out-refs, keeps one entry in
	/// memory for each object reached and examines every slot of each non-root dimension. It reads no object.
	/// </remarks>
	public void GarbageCollect() {
		// A space without the trait has no reference indexes and stores no pointers
		if (!HasGarbageCollection)
			return;

		using (EnterAccessScope()) {
			// Store what is modified first, so that the references describe the objects as they are now
			if (AutoSave)
				SaveModifiedObjects();

			// Start from what the objects of root dimensions reference. The rows are read to the end before any lookup, since both read the same tree
			var reached = new HashSet<ObjectSpaceObjectReference>();
			var pending = new Stack<ObjectSpaceObjectReference>();
			foreach (var row in _outReferences)
				if (Definition.Dimensions[row.Key.DimensionIndex].IsRoot)
					foreach (var target in row)
						if (reached.Add(target))
							pending.Push(target);

			// Follow the out-refs of each object reached until nothing new turns up
			while (pending.Count > 0)
				foreach (var target in _outReferences[pending.Pop()])
					if (reached.Add(target))
						pending.Push(target);

			// Sweep every physical slot of each non-root dimension. The live count is no bound, because slots below it may be recycled.
			// Objects that were never saved have no slot and are left alone
			for (short dimIdx = 0; dimIdx < Definition.Dimensions.Length; dimIdx++) {
				// Skip root dimensions, their objects are never garbage-collected
				var dimensionDef = Definition.Dimensions[dimIdx];
				if (dimensionDef.IsRoot)
					continue;

				// Skip recycled (already deleted) rows and collect each remaining row that was not reached
				var container = _dimensions[dimensionDef.ObjectType].Container;
				for (var rowIdx = 0L; rowIdx < container.ListCount; rowIdx++) {
					var objRef = new ObjectSpaceObjectReference(dimIdx, rowIdx);
					if (!container.IsRecycled(rowIdx) && !reached.Contains(objRef))
						Collect(objRef);
				}
			}

			// The sweep examined every object, so nothing is left for the collection on save and delete
			_collectionCandidates.Clear();
		}
	}

	/// <summary>Attempts to open borrowed raw storage using the supplied byte order and recorded settings.</summary>
	public static bool TryOpenFromStream(Stream rawStream, Endianness endianness, out ObjectSpace objectSpace)
		=> ObjectSpaceStorageHelper.TryOpenFromStream(rawStream, endianness, out objectSpace);

	public virtual void Flush() {
		using var accessScope = EnterAccessScope();

		// save any modified objects (persistence ignorance)
		if (AutoSave)
			SaveModifiedObjects();

		// ensure all dirty merkle-trees are fully calculated
		foreach(var dimension in _dimensions.Values) 
		foreach(var merkleTreeIndex in dimension.Container.ObjectStream.Streams.Attachments.Values.Where(x => x is MerkleTreeIndex).Cast<MerkleTreeIndex>())
			merkleTreeIndex.Flush();

		// ensure any spatial merkle-trees are fully calculated
		foreach (var spatialTreeIndex in _streams.Attachments.Values.Where(x => x is ObjectSpaceMerkleTreeIndex).Cast<ObjectSpaceMerkleTreeIndex>())
			spatialTreeIndex.Flush();

		// flush the underlying stream that maps entire object-space
		Streams.RootStream.Flush();
	}

	public virtual void Dispose() {
		if (FlushOnDispose && !Tools.Runtime.IsInExceptionContext())
			Flush();

		// Closing the dimensions writes to the space's streams. Streams that were never initialized have no lock to take
		using (_streams.Initialized ? EnterAccessScope() : (AccessScope?)null)
			Unload();
		_streams.Dispose();
		Disposables.Dispose();
	}

	/// <summary>Whether <paramref name="type"/> is a dimension of this space, whose objects are stored as pointers inside other objects.</summary>
	internal bool IsDimensionType(Type type)
		=> _dimensionTypes.Contains(type);

	/// <summary>
	/// Gets the pointer to store for a tracked object, which names its dimension and slot. An object that was never saved has no
	/// slot yet. Its pointer names no object and reads back as null, so that a provisional slot number never enters storage.
	/// </summary>
	internal bool TryGetPointer(object item, out ObjectSpaceObjectReference pointer) {
		// An untracked object has no place in this space
		if (!_instanceTracker.TryGetRef(item, out pointer))
			return false;

		// An unsaved object has only a provisional slot number, which another object may receive before this one is stored
		if (_instanceTracker.IsProvisional(item))
			pointer = pointer with { ObjectIndex = UnsavedObjectIndex };
		return true;
	}

	/// <summary>
	/// Gets the pointer a comparison writes for a dimension object. A saved object gives the slot it has. An object that was never
	/// saved, or that the space has never seen, gives a pointer at no object. No baseline keeps such a pointer, since an object
	/// that was written with one is written again once its target has a slot, so the owner of that object always compares as changed.
	/// </summary>
	internal ObjectSpaceObjectReference GetComparisonPointer(object item)
		=> TryGetPointer(item, out var pointer) ? pointer : new ObjectSpaceObjectReference(GetDimensionIndex(item.GetType()), UnsavedObjectIndex);

	/// <summary>
	/// Resolves an <see cref="ObjectSpaceObjectReference"/> to a live object instance.
	/// Checks the InstanceTracker cache first (no I/O), then the reads under way in <paramref name="operation"/>; if not found, loads
	/// from the dimension's stream as part of that operation. Used by <see cref="ObjectSpaceSerializationContext"/> to resolve each
	/// pointer it reads.
	/// </summary>
	internal object ResolveReference(ObjectSpaceObjectReference objRef, ReadOperation operation) {
		// A pointer that was written for an object without a slot names no object
		if (objRef.ObjectIndex == UnsavedObjectIndex)
			return null;

		// Fast path: check if the object is already in the instance cache
		if (_instanceTracker.TryResolveRef(objRef, out var item))
			return item;

		// An object whose read is under way is being pointed back at by an object it references. Its instance exists already
		if (operation.InProgress.TryGetValue(objRef, out var context))
			return context.GetDeserializedObject(0);

		// A pointer at a freed slot names no object (GC). One exists only while a delete writes again the objects that referenced
		// the deleted object, and every read meanwhile sees it so, including the reads that the indexes of a dimension make
		if (HasGarbageCollection && _dimensions[Definition.Dimensions[objRef.DimensionIndex].ObjectType].Container.IsRecycled(objRef.ObjectIndex))
			return null;

		// Slow path: load from the dimension's stream and cache it
		return LoadAndTrack(objRef, operation);
	}

	/// <summary>Loads the permanent clustered container, dimensions and optional ObjectSpace Merkle attachment.</summary>
	protected override void LoadInternal() {
		const int ObjectSpaceMerkleTreeReservedStreamIndex = 0;
		Guard.Against(_loaded, "ObjectSpace already loaded.");

		Definition.Validate().ThrowOnFailure();

		// Load ObjectStream streams
		if (_streams.RequiresLoad)
			_streams.Load();

		// The streams of the dimensions and attachments are read and written below, which takes the lock
		using var accessScope = EnterAccessScope();

		// The reference indexes of garbage collection need reserved streams, which storage created without them does not have
		var requiredReservedStreams = ObjectSpaceStorageHelper.CountReservedStreams(Traits);
		if (HasGarbageCollection && _streams.Header.ReservedStreams < requiredReservedStreams)
			throw new InvalidDataException(
				$"An ObjectSpace with garbage collection requires {requiredReservedStreams} reserved streams, but its storage has {_streams.Header.ReservedStreams}."
			);

		// Ensure all dimension streams are created on the first load
		var isFirstTimeLoad = (_streams.Header.StreamCount - _streams.Header.ReservedStreams) == 0;
		if (isFirstTimeLoad) {
			// Create dimension streams
			for (var i = 0; i < Definition.Dimensions.Length; i++) {
				_streams.AddBytes(ReadOnlySpan<byte>.Empty);
			}
		}

		// Check streams and dimensions match
		var dimensionStreams = _streams.Header.StreamCount - _streams.Header.ReservedStreams;
		Guard.Ensure(dimensionStreams == Definition.Dimensions.Length, $"Unexpected stream count {Definition?.Dimensions.Length}, expected {dimensionStreams}");

		// Add dimensions to object space
		for (var ix = 0; ix < Definition.Dimensions.Length; ix++) {
			var dimensionDefinition = Definition.Dimensions[ix];
			if (!isFirstTimeLoad && HasMetaData && _streams.GetStreamDescriptor(_streams.Header.ReservedStreams + ix).Size == 0)
				throw new InvalidDataException("A metadata-enabled ObjectSpace requires metadata on every dimension ObjectStream.");
			var dimension = BuildDimension(dimensionDefinition, ix);
			_dimensions.Add(dimensionDefinition.ObjectType, dimension);
		}

		// Attach object space merkle-tree (if applicable)
		if (Definition.Traits.HasFlag(ObjectSpaceTraits.Merkleized)) {
			if (isFirstTimeLoad) {
				// On first load, we need to pre-fill the spatial-tree with an empty tree that denotes all null leafs for each dimension.
				// This is to ensure when spatial tree is loaded that it's buffer matches what is expected. This is ugly
				// but safe since the merkle-tree and it's mapped stream are kept 1-1 consistent at all times.
				_streams.UpdateBytes(
					ObjectSpaceMerkleTreeReservedStreamIndex, 
					MerkleTreeStorageAttachment.GenerateBytes(
						Definition.HashFunction, 
						Tools.Collection.RepeatValue(Hashers.ZeroHash(Definition.HashFunction), dimensionStreams)
					)
				);
			}

			var spaceTree = new ObjectSpaceMerkleTreeIndex(
				this,
				_streams,
				Sphere10FrameworkDefaults.DefaultSpatialMerkleTreeIndexName,
				Sphere10FrameworkDefaults.DefaultMerkleTreeIndexName,
				Definition.HashFunction, 
				isFirstTimeLoad
			);
			_streams.RegisterAttachment(spaceTree);

		}

		// Attach the persisted ref indexes if GC is enabled. Each takes the next two reserved streams after the spatial tree, out-refs first.
		// They hold what was stored, so a reopened space finds every reference again without reading an object
		if (HasGarbageCollection) {
			_outReferences = new ObjectSpaceReferenceIndex(_streams, ObjectSpaceReferenceIndex.OutReferencesName);
			_inReferences = new ObjectSpaceReferenceIndex(_streams, ObjectSpaceReferenceIndex.InReferencesName);
			_streams.RegisterAttachment(_outReferences);
			_streams.RegisterAttachment(_inReferences);
		}

		_loaded = true;
	}

	protected void SaveModifiedObjects() {
		Guard.Ensure(AutoSave, "AutoSave is not enabled");
		using (EnterAccessScope()) {
			var changedObjects =
				_instanceTracker
					.GetInstances()
					.Where(HasChanged)
					.ToArray();
			foreach(var changedObject in changedObjects) {
				// check if still changed (prior connected object may have saved it recursively)
				if (HasChanged(changedObject))
					Save(changedObject);
			}

			// Every modified object is stored now, so what lost an owner since the last flush is judged by current references.
			// Collecting earlier could remove an object that a modified object, not yet stored, has come to reference
			if (HasGarbageCollection)
				CollectOrphans();
		}
	}

	protected void Unload() {
		// close all object containers when rolling back
		foreach (var disposable in _dimensions.Values.Cast<IDisposable>())
			disposable.Dispose();
		_dimensions.Clear();
		_instanceTracker.Clear();

		// Release the persisted ref indexes on unload, which detach with the other attachments below.
		// What was pending for them belongs to the state being unloaded
		_outReferences = null;
		_inReferences = null;
		_collectionCandidates.Clear();

		// unsubscribe to RollingBack event prevent re-entrant unloads (disposal of Streams will result in internal rollback event)
		_streams.UnloadAttachments();


		// Mark as loaded
		_loaded = false;
	}

	protected int AcceptNewInternal(Type itemType, object item) {
		using var accessScope = EnterAccessScope();
		var dimension = GetDimension(itemType);
		if (AutoSave)
			dimension.Definition.ChangeTracker.SetChanged(item, true);

		// Reserve a provisional index beyond every physical slot, including recycled holes.
		var provisionalIndex = _instanceTracker.TrackNew(item, dimension.Container.ListCount);

		// Eagerly assign an ObjectSpaceObjectReference with the provisional ObjectIndex (Task 6).
		// This ensures the reference is always available before serialization begins.
		// It will be replaced with the real persisted index during SaveInternal.
		var dimIdx = GetDimensionIndex(itemType);
		_instanceTracker.TrackRef(item, new ObjectSpaceObjectReference(dimIdx, provisionalIndex));

		return (int)provisionalIndex;
	}

	protected long CountInternal(Type itemType) {
		using (EnterAccessScope()) {
			var dimension = GetDimension(itemType);
			return dimension.Container.Count + _instanceTracker.GetProvisionalCount(itemType);
		}
	}

	/// <summary>Stores a tracked or new object and applies the configured dirty and reference-tracking behavior.</summary>
	/// <remarks>
	/// With garbage collection, the unsaved objects that the object references are stored first, so that every pointer written
	/// names the slot its target has. The pointers written are then compared with the object's persisted out-refs, both ref
	/// indexes are updated for the difference, and a target that lost its last in-ref is collected. With AutoSave that
	/// collection waits for the end of the flush.
	/// </remarks>
	protected long SaveInternal(Type itemType, object item)
		=> SaveInternal(itemType, item, new SaveOperation());

	/// <summary>
	/// Lets go of every object the space tracks. An object is read again from storage the next time it is asked for, and an
	/// instance handed out before is no longer known to the space. An object that was created and never saved is forgotten.
	/// </summary>
	protected void ReleaseTrackedObjects()
		=> _instanceTracker.Clear();

	/// <summary>Removes a tracked object and updates reference collection when that trait is enabled.</summary>
	/// <remarks>
	/// With garbage collection, the object's out-refs leave both ref indexes, and each object it referenced that is now without
	/// an in-ref is collected, which repeats for what those referenced. With AutoSave that collection waits for the end of
	/// the flush. An object that still references the deleted one is written again without that pointer and leaves the indexes
	/// as its owner, so that no stored pointer and no index row names the freed slot. That reads and writes the stored object
	/// and leaves an instance in memory as it is, which <see cref="SaveInternal(Type, object)"/> refuses until it lets go of the deleted object.
	/// </remarks>
	protected void DeleteInternal(Type itemType, object item) {
		using (EnterAccessScope()) {
			// Get tracked index of item instance
			if (!_instanceTracker.TryGetIndexOf(item, out var index))
				throw new InvalidOperationException($"Instance of {item.GetType().ToStringCS()} was not tracked");

			// Check if persisted before untracking (provisional objects haven't been written to storage)
			var isPersisted = !_instanceTracker.IsProvisional(item);

			// Stop tracking instance
			_instanceTracker.Untrack(item);

			// Remove it from the dimension only if it was persisted
			var dimension = GetDimension(itemType);
			if (isPersisted)
				dimension.Container.Recycle(index);

			// --- GC reference cleanup and cascade. An object that was never stored has no refs in the indexes ---
			if (HasGarbageCollection && isPersisted) {
				// The object is no longer a candidate itself, and what it referenced may now be without an owner
				var objRef = new ObjectSpaceObjectReference(GetDimensionIndex(itemType), index);
				_collectionCandidates.Remove(objRef);
				ReleaseOutReferences(objRef);
				if (!AutoSave)
					CollectOrphans();

				// Objects that still reference the deleted one are written again without that pointer, because its slot may go to a
				// new object. Each is read from storage, where the pointer names the freed slot and so resolves to nothing, and no
				// instance in memory is touched
				foreach (var ownerRef in _inReferences[objRef]) {
					var ownerContainer = _dimensions[Definition.Dimensions[ownerRef.DimensionIndex].ObjectType].Container;
					ownerContainer.Update(ownerRef.ObjectIndex, ownerContainer.ObjectStream.LoadItem(ownerRef.ObjectIndex));
					_outReferences.Remove(ownerRef, objRef);
				}
				_inReferences.RemoveAll(objRef);
			}
		}
	}

	/// <summary>Builds a dimension over its existing child stream and registers the schema's ordered attachments.</summary>
	protected virtual Dimension BuildDimension(ObjectSpaceDefinition.DimensionDefinition dimensionDefinition, int spatialStreamIndex) {

		// Get the stream designated for this dimension from the object space. The stream stays open for as long as the space does and does not
		// keep the lock, which belongs to the thread that takes it. Every operation takes the lock for itself, so a space can be used from any
		// thread and by a method that awaits between its operations
		var dimensionStream = _streams.Open(_streams.Header.ReservedStreams + spatialStreamIndex, false, false);
		ClusteredStreams clusteredDimensionStream = null;
		try {

			var dimensionClusterSize = SanitizeContainerClusterSize(dimensionDefinition.AverageObjectSizeBytes ?? _defaultDimensionClusterSize);
			clusteredDimensionStream = ObjectSpaceStorageHelper.CreateDimensionStorage(dimensionStream, dimensionDefinition, Definition, Serializers, dimensionClusterSize, _streams.Endianness);

			// A dimension is stored inside the space's own streams, so both have one lock, and whoever works on a dimension directly holds it too
			clusteredDimensionStream.ParentCriticalObject = _streams;

			// Construct the object stream collection which uses the clustered stream collection which maps over the dimension's stream
			var objectStream =
				typeof(ObjectStream<>)
					.MakeGenericType(dimensionDefinition.ObjectType)
					.ActivateWithCompatibleArgs(
						clusteredDimensionStream,
						CreateItemSerializer(dimensionDefinition.ObjectType),
						false
					) as ObjectStream;
			objectStream.OwnsStreams = true;

			// construct the required indexes for the dimension
			foreach (var index in dimensionDefinition.Indexes) {
				IClusteredStreamsAttachment metaDataObserver = index.Type switch {
					ObjectSpaceDefinition.IndexType.Identifier => BuildIdentifier(objectStream, dimensionDefinition, index),
					ObjectSpaceDefinition.IndexType.UniqueKey => BuildUniqueKey(objectStream, dimensionDefinition, index),
					ObjectSpaceDefinition.IndexType.Index => BuildIndex(objectStream, dimensionDefinition, index),
					ObjectSpaceDefinition.IndexType.RecyclableIndexStore => BuildRecyclableIndexStore(objectStream, dimensionDefinition, index),
					ObjectSpaceDefinition.IndexType.MerkleTree => BuildMerkleTreeIndex(objectStream, dimensionDefinition, index),
					_ => throw new ArgumentOutOfRangeException()
				};
				objectStream.Streams.RegisterAttachment(metaDataObserver);
			}

			ObjectSpaceStorageHelper.ValidateDimensionStorage(dimensionStream, clusteredDimensionStream.RequiredReservedStreams, _streams.Endianness);

			// Construct a suitable a comparer
			var comparer = Comparers.GetEqualityComparer(dimensionDefinition.ObjectType);

			// Construct the object collection which uses the underlying object stream
			var list = (IStreamMappedCollection)typeof(StreamMappedRecyclableList<>)
				.MakeGenericType(dimensionDefinition.ObjectType)
				.ActivateWithCompatibleArgs(
					objectStream,
					dimensionDefinition.Indexes.First(x => x.Type == ObjectSpaceDefinition.IndexType.RecyclableIndexStore).Name,
					comparer,
					false
				);
			Tools.Reflection.SetPropertyValue(list, nameof(StreamMappedRecyclableList<int>.OwnsContainer), true);

			// load list if applicable
			if (list is ILoadable { RequiresLoad: true } loadable)
				loadable.Load();


			// construct a typed dimension object for client
			var dimension = (Dimension)Activator.CreateInstance(
				typeof(Dimension<>).MakeGenericType(dimensionDefinition.ObjectType),
				new object[] { dimensionDefinition, list }
			);

			return dimension;
		} catch {
			if (clusteredDimensionStream == null)
				dimensionStream.Dispose();
			else
				clusteredDimensionStream.Dispose();
			throw;
		}
	}

	/// <summary>Creates the identifier attachment using its resolved tree specification and member serializer.</summary>
	protected virtual IClusteredStreamsAttachment BuildIdentifier(ObjectStream dimension, ObjectSpaceDefinition.DimensionDefinition dimensionDefinition, ObjectSpaceDefinition.IndexDefinition indexDefinition) {
		// NOTE: same as BuildUniqueKey, but may have differentiating functionality in future
		var keyComparer = Comparers.GetEqualityComparer(indexDefinition.Member.PropertyType);
		var keySerializer = Serializers.GetSerializer(indexDefinition.Member.PropertyType);
		var bTreeSpec = indexDefinition.BTreeSpec;
		return
			keySerializer.IsConstantSize ?
				IndexFactory.CreateUniqueMemberIndex(dimension, indexDefinition.Name, indexDefinition.Member, keySerializer, keyComparer, bTreeSpec) :
				IndexFactory.CreateUniqueMemberChecksumIndex(dimension, indexDefinition.Name, indexDefinition.Member, keySerializer, null, null, keyComparer, indexDefinition.NullPolicy, bTreeSpec);
	}

	/// <summary>Creates a unique-key attachment with the recorded tree layout and null-key policy.</summary>
	protected virtual IClusteredStreamsAttachment BuildUniqueKey(ObjectStream dimension, ObjectSpaceDefinition.DimensionDefinition dimensionDefinition, ObjectSpaceDefinition.IndexDefinition indexDefinition) {
		var keyComparer = Comparers.GetEqualityComparer(indexDefinition.Member.PropertyType);
		var keySerializer = Serializers.GetSerializer(indexDefinition.Member.PropertyType);
		var bTreeSpec = indexDefinition.BTreeSpec;
		return
			keySerializer.IsConstantSize ?
				IndexFactory.CreateUniqueMemberIndex(dimension, indexDefinition.Name, indexDefinition.Member, keySerializer, keyComparer, bTreeSpec) :
				IndexFactory.CreateUniqueMemberChecksumIndex(dimension, indexDefinition.Name, indexDefinition.Member, keySerializer, null, null, keyComparer, indexDefinition.NullPolicy, bTreeSpec);
	}

	/// <summary>Creates a nonunique member attachment with the recorded tree layout and null-key policy.</summary>
	protected virtual IClusteredStreamsAttachment BuildIndex(ObjectStream dimension, ObjectSpaceDefinition.DimensionDefinition dimensionDefinition, ObjectSpaceDefinition.IndexDefinition indexDefinition) {
		var keyComparer = Comparers.GetEqualityComparer(indexDefinition.Member.PropertyType);
		var keySerializer = Serializers.GetSerializer(indexDefinition.Member.PropertyType);
		var bTreeSpec = indexDefinition.BTreeSpec;
		return
			keySerializer.IsConstantSize ?
				IndexFactory.CreateMemberIndex(dimension, indexDefinition.Name, indexDefinition.Member, keySerializer, keyComparer, bTreeSpec) :
				IndexFactory.CreateMemberChecksumIndex(dimension, indexDefinition.Name, indexDefinition.Member, keySerializer, null, null, keyComparer, indexDefinition.NullPolicy, bTreeSpec);
	}

	protected virtual IClusteredStreamsAttachment BuildRecyclableIndexStore(ObjectStream dimension, ObjectSpaceDefinition.DimensionDefinition dimensionDefinition, ObjectSpaceDefinition.IndexDefinition indexDefinition)
		=> new RecyclableIndexIndex(dimension, indexDefinition.Name);

	protected virtual IClusteredStreamsAttachment BuildMerkleTreeIndex(ObjectStream dimension, ObjectSpaceDefinition.DimensionDefinition dimensionDefinition, ObjectSpaceDefinition.IndexDefinition indexDefinition)
		=> new MerkleTreeIndex(dimension, indexDefinition.Name, new ObjectStreamItemHasher(dimension, Definition.HashFunction), Definition.HashFunction);

	/// <summary>Gets the dimension serializer and adds ObjectSpace reference handling when garbage collection is enabled.</summary>
	protected virtual IItemSerializer CreateItemSerializer(Type objectType) {
		// Get the base serializer from the factory (typically a CompositeSerializer wrapped in ReferenceSerializer)
		var baseSerializer = Serializers.GetSerializer(objectType);

		// If GC is enabled, wrap the serializer with ObjectSpaceReferenceSerializer to support
		// external references for dimension objects. The wrapper creates an ObjectSpaceSerializationContext
		// so that dimension-typed properties are serialized as lightweight ObjectSpaceObjectReference
		// pointers instead of inline objects.
		if (HasGarbageCollection) {
			var wrapperType = typeof(ObjectSpaceReferenceSerializer<>).MakeGenericType(objectType);
			baseSerializer = (IItemSerializer)Activator.CreateInstance(wrapperType, baseSerializer, this);
		}

		return baseSerializer;
	}

	protected virtual int SanitizeContainerClusterSize(int? clusterSizeB)
		=> Tools.Values.ClipValue(
			clusterSizeB.GetValueOrDefault(), 
			Sphere10FrameworkDefaults.SmallestRecommendedClusterSize, 
			Sphere10FrameworkDefaults.LargestRecommendedClusterSize
		);

	/// <summary>
	/// Returns the ordinal index of the dimension for the given CLR type.
	/// This index is the <see cref="ObjectSpaceObjectReference.DimensionIndex"/> component.
	/// </summary>
	private short GetDimensionIndex(Type itemType) {
		for (var i = 0; i < Definition.Dimensions.Length; i++) {
			if (TypeEquivalenceComparer.Instance.Equals(Definition.Dimensions[i].ObjectType, itemType))
				return (short)i;
		}
		throw new InvalidOperationException($"Type '{itemType.ToStringCS()}' is not a registered dimension");
	}

	/// <summary>
	/// Stores an object as part of <paramref name="operation"/>, which the saves of the unsaved objects it references share.
	/// </summary>
	private long SaveInternal(Type itemType, object item, SaveOperation operation) {
		using (EnterAccessScope()) {
			// Get the item index (if applicable)
			if (!_instanceTracker.TryGetIndexOf(item, out var index))
				index = AcceptNewInternal(itemType, item);

			// Get underlying stream mapped collection
			var dimension = GetDimension(itemType);

			// Store the unsaved objects this one references first (GC). A pointer is the slot of its target, which an unsaved object
			// only receives when it is stored. Sizing the object finds its targets without writing anything. A space that compares at
			// flush always sizes, because the object may reference an object the space does not know yet, which sizing accepts as new
			if (HasGarbageCollection && (HasCompareAtFlush || _instanceTracker.ProvisionalCount > (_instanceTracker.IsProvisional(item) ? 1 : 0))) {
				operation.InProgress.Add(item);
				try {
					using var sizingContext = new ObjectSpaceSerializationContext(this, item, null);
					dimension.Container.ObjectStream.ItemSerializer.PackedCalculateSize(sizingContext, item);
					foreach (var target in sizingContext.Targets)
						if (_instanceTracker.IsProvisional(target) && !operation.InProgress.Contains(target))
							SaveInternal(target.GetType(), target, operation);
				} finally {
					operation.InProgress.Remove(item);
				}

				// Storing other new objects of this type may have moved the provisional index of this one
				index = _instanceTracker.GetIndexOf(item);
			}

			// Write the object. With garbage collection it is written with a context of this space, which records the dimension objects
			// it writes as pointers. Without it the dimension's serializer stores every object inline and needs no context of the space
			using var writeContext = HasGarbageCollection ? new ObjectSpaceSerializationContext(this, item, null) : null;
			if (!_instanceTracker.IsProvisional(item)) {
				// Update existing persisted object
				dimension.Container.Update(index, item, writeContext);
			} else {
				// Add new object to storage
				var provisionalIndex = index;
				dimension.Container.Add(item, writeContext, out index);
				_instanceTracker.MarkPersisted(item);

				// Update tracked index and ObjectSpaceObjectReference only if the real index differs from provisional
				if (index != provisionalIndex) {
					// Another new object of this type holds the slot as its provisional index when new objects are saved in
					// another order than they were created in. It takes over the provisional index that this object gives up
					var objRef = new ObjectSpaceObjectReference(GetDimensionIndex(itemType), index);
					if (_instanceTracker.TryGet(item.GetType(), index, out var displaced) && _instanceTracker.IsProvisional(displaced)) {
						_instanceTracker.Untrack(item);
						_instanceTracker.Track(displaced, provisionalIndex);
						_instanceTracker.TrackRef(displaced, new ObjectSpaceObjectReference(objRef.DimensionIndex, provisionalIndex));
					}
					_instanceTracker.Track(item, index);
					_instanceTracker.TrackRef(item, objRef);
				}
			}

			// Mark as unchanged
			dimension.Definition.ChangeTracker.SetChanged(item, false);

			// --- GC reference tracking ---
			if (HasGarbageCollection) {
				// Resolve the pointers written to the slots they name. A target that is still unsaved is one whose own save is under
				// way further out, which happens when unsaved objects reference each other. Its slot is not known yet, so this
				// object is written again once it is, and the reference enters the indexes then
				var selfRef = new ObjectSpaceObjectReference(GetDimensionIndex(itemType), index);
				var currentOutRefs = new HashSet<ObjectSpaceObjectReference>();
				foreach (var target in writeContext.Targets) {
					if (_instanceTracker.IsProvisional(target)) {
						Guard.Ensure(operation.InProgress.Contains(target), "An unsaved object was not stored before the object that references it");
						operation.WrittenBeforeTheirTargets.Add(item);
					} else if (_instanceTracker.TryGetRef(target, out var targetRef)) {
						currentOutRefs.Add(targetRef);
					}
				}

				// Diff with the previous persisted out-refs (empty if this is a new object). A removed ref leaves both indexes and
				// its target may now be without an owner. An added ref enters both indexes
				var previousOutRefs = new HashSet<ObjectSpaceObjectReference>(_outReferences[selfRef]);
				foreach (var removedTarget in previousOutRefs.Where(x => !currentOutRefs.Contains(x))) {
					_outReferences.Remove(selfRef, removedTarget);
					_inReferences.Remove(removedTarget, selfRef);
					_collectionCandidates.Add(removedTarget);
				}
				foreach (var addedTarget in currentOutRefs.Where(x => !previousOutRefs.Contains(x))) {
					_outReferences.Add(selfRef, addedTarget);
					_inReferences.Add(addedTarget, selfRef);
				}

				// The outermost save completes what the saves inside it left open
				if (operation.InProgress.Count == 0) {
					// Write again each object that points at an object which had no slot when it was written
					foreach (var owner in operation.WrittenBeforeTheirTargets.ToArray())
						if (operation.WrittenBeforeTheirTargets.Remove(owner))
							SaveInternal(owner.GetType(), owner, operation);

					// Cascade GC: collect former targets that are now orphaned. With AutoSave the flush does this
					if (!AutoSave)
						CollectOrphans();
				}
			}

			// Take the baseline of what was stored (CompareAtFlush). An object that was written with a pointer at a target without a
			// slot is written again once the target has one, and takes its baseline again then
			if (HasCompareAtFlush)
				_instanceTracker.SetBaseline(item, CalculateComparisonHash(item));
			return index;
		}
	}

	/// <summary>
	/// Reads the object in the slot that <paramref name="objRef"/> names and tracks its instance, as part of <paramref name="operation"/>.
	/// A read that no other read led to passes null and begins an operation of its own, which the reads it leads to share. The object
	/// is read with a context of this space that is registered in the operation, so that stored objects that reference each other can be read.
	/// </summary>
	private object LoadAndTrack(ObjectSpaceObjectReference objRef, ReadOperation operation) {
		// An object that this one references resolves a pointer back at this one through its context, for as long as the read lasts
		operation ??= new ReadOperation();
		var dimension = _dimensions[Definition.Dimensions[objRef.DimensionIndex].ObjectType];
		object item;
		using (var context = new ObjectSpaceSerializationContext(this, null, operation)) {
			operation.InProgress.Add(objRef, context);
			try {
				item = dimension.Container.ObjectStream.LoadItem(objRef.ObjectIndex, context);
			} finally {
				operation.InProgress.Remove(objRef);
			}
		}

		// Track the loaded instance
		_instanceTracker.Track(item, objRef.ObjectIndex);
		dimension.Definition.ChangeTracker.SetChanged(item, false);

		// Eagerly assign the ObjectSpaceObjectReference so it is known before any serialization
		_instanceTracker.TrackRef(item, objRef);

		// Take the baselines of what was read once the outermost read has ended (CompareAtFlush). Until then the object being read
		// is not tracked, so an object that points back at it would be hashed with a pointer at no object and never compare as equal
		if (HasCompareAtFlush) {
			operation.BaselinesDue.Add(item);
			if (operation.InProgress.Count == 0) {
				foreach (var loaded in operation.BaselinesDue)
					_instanceTracker.SetBaseline(loaded, CalculateComparisonHash(loaded));
				operation.BaselinesDue.Clear();
			}
		}
		return item;
	}

	// --- Comparison helper methods (CompareAtFlush) ---

	/// <summary>
	/// Whether a flush has to save a tracked object. A set dirty flag says so without a comparison. A space that compares at flush
	/// also saves an object that has no baseline, which was never stored, and one whose hash differs from its baseline.
	/// </summary>
	private bool HasChanged(object item)
		=> _dimensions[item.GetType()].Definition.ChangeTracker.HasChanged(item)
			|| HasCompareAtFlush
			&& (!_instanceTracker.TryGetBaseline(item, out var baseline) || !ByteArrayEqualityComparer.Instance.Equals(baseline, CalculateComparisonHash(item)));

	/// <summary>
	/// Hashes a tracked object as it would be stored now, without storing anything. With garbage collection the dimension objects
	/// it references are hashed as the pointers a save would write, and without it as part of the object, which is how each is stored.
	/// </summary>
	private byte[] CalculateComparisonHash(object item) {
		// Serialize with a context that only reads. The plain context writes every object inline, as a space without pointers stores it
		using var stream = new MemoryStream();
		using var writer = new EndianBinaryWriter(EndianBitConverter.For(_streams.Endianness), stream, leaveOpen: true);
		using var context = HasGarbageCollection ? new ObjectSpaceComparisonContext(this, item) : new SerializationContext();
		_dimensions[item.GetType()].Container.ObjectStream.ItemSerializer.PackedSerialize(item, writer, context);
		writer.Flush();

		// The hash stands for the bytes, so that a tracked object costs a few bytes of baseline whatever its size
		return Hashers.Hash(CHF.SHA2_256, stream.GetBuffer().AsSpan(0, (int)stream.Length));
	}

	// --- GC helper methods ---

	/// <summary>
	/// Collects each object that lost an owner and now has no in-ref, then what those objects referenced, until none is left.
	/// It reads and writes rows of the two ref indexes only. It scans no dimension and reads no object.
	/// Processes the candidates round by round instead of by recursion (avoids stack overflow from deep reference chains).
	/// </summary>
	private void CollectOrphans() {
		while (_collectionCandidates.Count > 0) {
			// Take the candidates there are now. Collecting one makes candidates of what it referenced, which the next round examines
			var candidates = _collectionCandidates;
			_collectionCandidates = new HashSet<ObjectSpaceObjectReference>();
			foreach (var candidate in candidates) {
				// Skip if this dimension is a root, since root objects are never auto-collected
				var dimensionDef = Definition.Dimensions[candidate.DimensionIndex];
				if (dimensionDef.IsRoot)
					continue;

				// Skip a slot that holds no object. The physical slot count bounds this, since the live count leaves out recycled slots
				var container = _dimensions[dimensionDef.ObjectType].Container;
				if (candidate.ObjectIndex >= container.ListCount || container.IsRecycled(candidate.ObjectIndex))
					continue;

				// Check persisted in-refs: only collect if truly zero incoming references
				if (!_inReferences.Contains(candidate))
					Collect(candidate);
			}
		}
	}

	/// <summary>
	/// Removes a stored object that nothing keeps alive. Its instance is no longer tracked, its slot is recycled and its
	/// out-refs are released, which makes candidates of the objects it referenced.
	/// </summary>
	private void Collect(ObjectSpaceObjectReference objRef) {
		// Untrack from InstanceTracker if loaded
		if (_instanceTracker.TryResolveRef(objRef, out var item))
			_instanceTracker.Untrack(item);

		// Recycle from the dimension, then clean up the persisted indexes
		_dimensions[Definition.Dimensions[objRef.DimensionIndex].ObjectType].Container.Recycle(objRef.ObjectIndex);
		ReleaseOutReferences(objRef);
	}

	/// <summary>
	/// Removes the out-refs of an object that has left the space from both ref indexes. The objects it referenced become
	/// candidates for collection, since each may now be without an owner.
	/// </summary>
	private void ReleaseOutReferences(ObjectSpaceObjectReference objRef) {
		// Each target forgets this owner before the owner's own row goes
		foreach (var target in _outReferences[objRef]) {
			_inReferences.Remove(target, objRef);
			_collectionCandidates.Add(target);
		}
		_outReferences.RemoveAll(objRef);
	}

	private Dimension<TItem> GetDimension<TItem>() 
		=> (Dimension<TItem>)GetDimension(typeof(TItem));

	private Dimension GetDimension(Type itemType) {
		if (!_dimensions.TryGetValue(itemType, out var dimension))
			throw new InvalidOperationException($"A dimension for type '{itemType.ToStringCS()}' was not registered");

		return dimension;
	}

	#region Aux Types

	/// <summary>
	/// One read of stored objects together with the reads it leads to, which share it. The context of each object read carries it,
	/// so it lives exactly as long as the read and nothing of it stays in the space.
	/// </summary>
	internal sealed class ReadOperation {

		/// <summary>
		/// Reads under way, by the object being read. An object that the one being read references can point back at it through
		/// this, before it is tracked, which is how a stored cycle of objects is read.
		/// </summary>
		public Dictionary<ObjectSpaceObjectReference, ObjectSpaceSerializationContext> InProgress { get; } = new();

		/// <summary>
		/// The objects read so far (CompareAtFlush). Each receives the baseline a flush compares it with when no read is under way
		/// any more, by which time every object it read is tracked. Objects are told apart by instance.
		/// </summary>
		public HashSet<object> BaselinesDue { get; } = new(ReferenceEqualityComparer.Instance);
	}

	/// <summary>One save together with the saves of the unsaved objects it references, which share it.</summary>
	private sealed class SaveOperation {

		/// <summary>
		/// The objects whose save is under way. An unsaved object that one of them references is stored first, unless it is itself
		/// in this set, which happens when unsaved objects reference each other. Objects are told apart by instance.
		/// </summary>
		public HashSet<object> InProgress { get; } = new(ReferenceEqualityComparer.Instance);

		/// <summary>
		/// Objects that were written with a pointer at an object that had no slot yet, because its own save was under way.
		/// Each is written once more when the outermost save ends, by which time every such slot is known.
		/// </summary>
		public HashSet<object> WrittenBeforeTheirTargets { get; } = new(ReferenceEqualityComparer.Instance);
	}

	public record Dimension(ObjectSpaceDefinition.DimensionDefinition Definition, IStreamMappedRecylableList Container) : IDisposable {
		public void Dispose() => (Container as IDisposable)?.Dispose();
	};

	public record Dimension<T>(ObjectSpaceDefinition.DimensionDefinition Definition, StreamMappedRecyclableList<T> Container) : Dimension(Definition, Container) {
		public new StreamMappedRecyclableList<T> Container => (StreamMappedRecyclableList<T>)base.Container;
	}

	#endregion

}


