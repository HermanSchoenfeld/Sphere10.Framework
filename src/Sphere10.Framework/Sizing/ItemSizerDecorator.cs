// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework;

public class ItemSizerDecorator<TItem, TObjectSizer> : IItemSizer<TItem> where TObjectSizer : IItemSizer<TItem> {
	internal TObjectSizer Internal;

	// This is a special purpose constructor needed for late binding of internal serializer
	// (needed by SerializerFactory when assembling serializers dynamically)
	internal ItemSizerDecorator() {
		Internal = default;
	}

	public ItemSizerDecorator(TObjectSizer internalSizer) {
		Guard.ArgumentNotNull(internalSizer, nameof(internalSizer));
		Internal = internalSizer;
	}

	public virtual bool SupportsNull => Internal.SupportsNull;

	public virtual bool IsConstantSize => Internal.IsConstantSize;

	public virtual long ConstantSize => Internal.ConstantSize;

	/// <summary>
	/// The fewest bytes that any item serializes to, which is unknown unless the decorator states it. The inner sizer's minimum is not passed on,
	/// because a decorator may write less than the sizer it wraps, as one that writes a null as a single byte does.
	/// </summary>
	internal virtual long MinimumSize => 0;

	long IItemSizer.MinimumSize => MinimumSize;

	public virtual long CalculateTotalSize(SerializationContext context, IEnumerable<TItem> items, bool calculateIndividualItems, out long[] itemSizes)
		=> Internal.CalculateTotalSize(context, items, calculateIndividualItems, out itemSizes);

	public virtual long CalculateSize(SerializationContext context, TItem item) => Internal.CalculateSize(context, item);
}

