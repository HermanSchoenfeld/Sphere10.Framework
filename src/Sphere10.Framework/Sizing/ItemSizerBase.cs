using System;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework;

public abstract class ItemSizerBase<TItem> : IItemSizer<TItem> {

	public virtual bool SupportsNull => false;

	public virtual bool IsConstantSize => false;

	public virtual long ConstantSize => throw new InvalidOperationException("Item sizer is not static");

	/// <summary>The fewest bytes that any item serializes to, or zero when the sizer states none.</summary>
	internal virtual long MinimumSize => 0;

	long IItemSizer.MinimumSize => MinimumSize;

	public virtual long CalculateTotalSize(SerializationContext context1, IEnumerable<TItem> items, bool calculateIndividualItems, out long[] itemSizes) {
		var sizes = items.Select(item => { 
			using var context = new SerializationContext(); 
			return CalculateSize(context, item); 
		}).ToArray();
		itemSizes = calculateIndividualItems ? sizes : null;
		return sizes.Sum();
	}

	public abstract long CalculateSize(SerializationContext context, TItem item);
}

