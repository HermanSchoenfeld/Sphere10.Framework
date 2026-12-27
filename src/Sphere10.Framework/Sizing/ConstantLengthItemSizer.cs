// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework;

// ReSharper disable PossibleInvalidOperationException
public class ConstantLengthItemSizer<TItem> : IItemSizer<TItem> {

	public ConstantLengthItemSizer(long staticSize, bool supportsNull) {
		Guard.ArgumentInRange(staticSize, 0, int.MaxValue, nameof(staticSize));
		ConstantSize = staticSize;
		SupportsNull = supportsNull;
	}

	public virtual bool SupportsNull { get; private set; }

	public bool IsConstantSize => true;

	public long ConstantSize { get; }

	/// <summary>The fewest bytes that any item serializes to, which is the size that every item has.</summary>
	internal long MinimumSize => ConstantSize;

	long IItemSizer.MinimumSize => MinimumSize;
	
	public long CalculateTotalSize(SerializationContext context, IEnumerable<TItem> items, bool calculateIndividualItems, out long[] itemSizes) {
		return CalculateTotalSize(items.Count(), calculateIndividualItems, out itemSizes);
	}

	public long CalculateTotalSize(long itemsCount, bool calculateIndividualItems, out long[] itemSizes) {
		var val = ConstantSize;
		var size = itemsCount * val;
		itemSizes = calculateIndividualItems ? Tools.Array.Gen(itemsCount, val) : null;
		return size;
	}

	public long CalculateSize(SerializationContext context, TItem item) => ConstantSize;
}

