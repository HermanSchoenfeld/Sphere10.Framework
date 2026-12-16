using Sphere10.Framework;


public interface IStreamMappedRecylableList : IRecyclableList, IStreamMappedCollection {
	long Count { get; }

	/// <summary>Adds an item, in a recycled slot when there is one, serializing it with <paramref name="context"/>.</summary>
	internal void Add(object item, SerializationContext context, out long index);

	/// <summary>Replaces the item in a slot that is in use, serializing it with <paramref name="context"/>.</summary>
	internal void Update(long index, object item, SerializationContext context);
}

