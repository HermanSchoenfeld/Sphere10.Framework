// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework;

/// <summary>
/// Serialization context of a comparison. An <see cref="ObjectSpace"/> with <see cref="ObjectSpaceTraits.CompareAtFlush"/> and
/// garbage collection serializes a tracked object with it, to hash the object as it would be stored without storing anything.
/// </summary>
/// <remarks>
/// It only reads. The object being compared is written in full and every other dimension object it leads to as a pointer, as
/// <see cref="ObjectSpaceSerializationContext"/> writes them. A saved object gives the slot it has. An object that was never
/// saved, or that the space has never seen, gives a pointer at no object, which no stored object holds, so that its owner
/// always compares as changed. Nothing is saved, no slot is assigned, no reference is recorded and an unknown object never
/// throws. It cannot read, since a comparison has nothing to resolve a pointer for.
/// </remarks>
internal sealed class ObjectSpaceComparisonContext : SerializationContext {

	private readonly ObjectSpace _objectSpace;
	private readonly object _rootItem;

	/// <summary>Creates the context of one comparison of <paramref name="rootItem"/>.</summary>
	public ObjectSpaceComparisonContext(ObjectSpace objectSpace, object rootItem) {
		// The space supplies the dimension types and the pointers
		Guard.ArgumentNotNull(objectSpace, nameof(objectSpace));
		Guard.ArgumentNotNull(rootItem, nameof(rootItem));
		_objectSpace = objectSpace;
		_rootItem = rootItem;
	}

	/// <summary>
	/// Determines whether <paramref name="item"/> is written as a pointer, which holds for every dimension object except the one
	/// being compared. Whether the space tracks the object makes no difference here.
	/// </summary>
	protected internal override bool TryClassifyAsExternalReference(object item) {
		// The object being compared is written in full, and so is an object whose type is no dimension
		if (ReferenceEquals(item, _rootItem) || !_objectSpace.IsDimensionType(item.GetType()))
			return false;

		// Every pointer has the same size, whatever it names
		SetLastClassifiedExternalReferenceSize(ObjectSpaceObjectReferenceSerializer.SerializedSize);
		return true;
	}

	/// <summary>Writes the pointer the space gives for <paramref name="item"/>, which names no object when the item has no slot.</summary>
	protected internal override void SerializeExternalReference(object item, EndianBinaryWriter writer)
		=> ObjectSpaceObjectReferenceSerializer.Instance.Serialize(_objectSpace.GetComparisonPointer(item), writer, this);
}
