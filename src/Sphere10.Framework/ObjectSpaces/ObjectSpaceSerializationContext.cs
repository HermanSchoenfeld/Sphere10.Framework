// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework;

/// <summary>
/// ObjectSpace-specific serialization context that provides external reference classification, serialization,
/// and resolution for dimension objects. Overrides the virtual methods on <see cref="SerializationContext"/>
/// to handle <see cref="ObjectSpaceObjectReference"/> pointers transparently.
/// </summary>
/// <remarks>
/// This context is created by the <see cref="ObjectSpace"/> for each object it sizes, writes or reads, and by
/// <see cref="ObjectSpaceReferenceSerializer{TItem}"/> for a serialization the ObjectSpace did not start. Everything that belongs to
/// one operation lives here or in the <see cref="ObjectSpace.ReadOperation"/> it carries, never in the ObjectSpace. It asks its ObjectSpace which types are dimensions,
/// which slot a tracked object has and which object a stored pointer names, so that the base
/// <see cref="SerializationContext"/> and <see cref="ReferenceSerializer{TItem}"/> remain ObjectSpace-ignorant.
/// The object being stored is its root item. That object is written in full, and every other dimension object
/// it leads to is written as a pointer.
/// </remarks>
internal sealed class ObjectSpaceSerializationContext : SerializationContext {

	private readonly ObjectSpace _objectSpace;
	private readonly object _rootItem;
	private readonly ObjectSpace.ReadOperation _readOperation;
	private readonly HashSet<object> _targets;

	/// <summary>
	/// Creates the context of one sizing or write of <paramref name="rootItem"/>, or of one read when <paramref name="rootItem"/> is null.
	/// A read belongs to <paramref name="readOperation"/>, which the reads it leads to share. A sizing or write reads nothing and has none.
	/// </summary>
	public ObjectSpaceSerializationContext(ObjectSpace objectSpace, object rootItem, ObjectSpace.ReadOperation readOperation) {
		// Targets are told apart by instance, since two distinct objects may compare as equal
		Guard.ArgumentNotNull(objectSpace, nameof(objectSpace));
		Guard.Argument(rootItem is null || readOperation is null, nameof(readOperation), "A sizing or write reads nothing");
		_objectSpace = objectSpace;
		_rootItem = rootItem;
		_readOperation = readOperation;
		_targets = new HashSet<object>(ReferenceEqualityComparer.Instance);
	}

	/// <summary>
	/// The distinct dimension objects that sizing or serialization has classified as external references so far.
	/// The ObjectSpace reads them after sizing an object, to store unsaved ones first, and after writing it, to record the references.
	/// </summary>
	public object[] Targets => _targets.ToArray();

	/// <summary>
	/// Determines whether <paramref name="item"/> is a dimension object that should be serialized as an
	/// external <see cref="ObjectSpaceObjectReference"/> pointer. Returns true if the item's CLR type is
	/// a registered dimension type, the object is tracked by the ObjectSpace and it is not the object being stored.
	/// Sets <see cref="SerializationContext.LastClassifiedExternalReferenceSize"/> on success.
	/// </summary>
	protected internal override bool TryClassifyAsExternalReference(object item) {
		// The object being stored is written in full. Classified as external it would be stored as a pointer to itself
		if (ReferenceEquals(item, _rootItem))
			return false;

		// Only objects whose CLR type is registered as a dimension are treated as external references
		var objType = item.GetType();
		if (!_objectSpace.IsDimensionType(objType))
			return false;

		// Look up the pre-assigned ObjectSpaceObjectReference from the ObjectSpace.
		// This reference was eagerly assigned during New<T>() or Get<T>(). An object that was deleted from the space has none.
		// A space that compares at flush takes an object it does not know for a new one, which the save of its owner then stores
		// first. That lets a plain class build its object graph with new, and it also stores a deleted object again while another
		// object still references it
		if (!_objectSpace.TryGetPointer(item, out _)) {
			if (!_objectSpace.Traits.HasFlag(ObjectSpaceTraits.CompareAtFlush))
				throw new InvalidOperationException(
					$"Dimension object of type {objType.ToStringCS()} is not tracked in the InstanceTracker — was it created outside of ObjectSpace.New<T>(), or deleted?"
				);
			_objectSpace.AcceptNew(item);
		}

		// Remember the target for the ObjectSpace, which records the reference once the object is written
		_targets.Add(item);
		SetLastClassifiedExternalReferenceSize(ObjectSpaceObjectReferenceSerializer.SerializedSize);
		return true;
	}

	/// <summary>
	/// Writes the <see cref="ObjectSpaceObjectReference"/> for the given dimension object to the stream.
	/// </summary>
	protected internal override void SerializeExternalReference(object item, EndianBinaryWriter writer) {
		// The pointer names the slot of the target. The ObjectSpace stores an unsaved target before its owner, and where it cannot,
		// it supplies a pointer at no object and writes the owner again once the target has its slot
		if (!_objectSpace.TryGetPointer(item, out var objRef))
			throw new InvalidOperationException($"Dimension object of type {item.GetType().ToStringCS()} is not tracked in the InstanceTracker");
		ObjectSpaceObjectReferenceSerializer.Instance.Serialize(objRef, writer, this);
	}

	/// <summary>
	/// Reads an <see cref="ObjectSpaceObjectReference"/> from the stream and resolves it to a live object
	/// instance via the ObjectSpace (which checks its tracked instances first, then the reads in progress of this read,
	/// then loads from the dimension's stream if needed).
	/// </summary>
	protected internal override object DeserializeAndResolveExternalReference(EndianBinaryReader reader) {
		// Only a read resolves pointers
		Guard.Ensure(_readOperation is not null, "A sizing or write context cannot read");
		return _objectSpace.ResolveReference(ObjectSpaceObjectReferenceSerializer.Instance.Deserialize(reader, this), _readOperation);
	}
}
