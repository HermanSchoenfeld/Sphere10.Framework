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
using System.Text;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Tests that the string and collection serializers, and the reader beneath them, trust a length or count that a stream announces only as far as the
/// stream holds the bytes for it. A stream that announces more is refused, and nothing of the announced size is reserved for it.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class AnnouncedLengthTests {
	// The count that a hostile stream announces, whose numbers would take a quarter of a gigabyte
	private const int HostileCount = 32 * 1024 * 1024;

	// The bytes that a hostile stream announces for a string or a byte array
	private const int HostileByteCount = HostileCount * sizeof(long);

	// The most that refusing a hostile stream may allocate on the thread that reads it
	private const long AllocationCeiling = 16 * 1024 * 1024;

	/// <summary>The collections that share the wire form of a count followed by the items.</summary>
	public enum CollectionKind {
		Array,
		List,
		Enumerable,
	}

	#region Strings

	/// <summary>A string comes back as it was written, from a stream that knows its length and from one that does not.</summary>
	[Test]
	public void StringsRoundTrip([Values(0, 1, 512, 513, 70000, 300000)] int length, [Values] bool seekable) {
		// The lengths lie on both sides of the buffer that is taken from the stack and of the step in which an unknown stream is read
		var serializer = new StringSerializer(Encoding.UTF8, SizeDescriptorStrategy.UseUInt32);
		var text = new string('A', length);
		using var reader = ReaderOver(serializer.SerializeBytesLE(text), seekable);
		using var context = SerializationContext.New;
		Assert.That(serializer.Deserialize(reader, context), Is.EqualTo(text));
	}

	/// <summary>A string length beyond the bytes that follow it is refused, whether or not the stream knows its length.</summary>
	[Test]
	public void StringLengthBeyondTheStreamIsRefused([Values(100, 2000)] int announced, [Values] bool seekable) {
		// Ten bytes follow the announced length
		var serializer = new StringSerializer(Encoding.UTF8, SizeDescriptorStrategy.UseUInt32);
		byte[] bytes = [.. EndianBitConverter.Little.GetBytes((uint)announced), .. Encoding.UTF8.GetBytes(new string('A', 10))];
		using var reader = ReaderOver(bytes, seekable);
		using var context = SerializationContext.New;
		Assert.That(() => serializer.Deserialize(reader, context), Throws.InstanceOf<InvalidDataException>());
	}

	/// <summary>A string length that nothing follows takes no buffer of that length, whether or not the stream knows its length.</summary>
	[Test]
	[NonParallelizable]
	public void AnnouncedStringLengthIsNotReserved([Values] bool seekable) {
		// The length is all that the stream holds
		var serializer = new StringSerializer(Encoding.UTF8, SizeDescriptorStrategy.UseUInt32);
		var bytes = EndianBitConverter.Little.GetBytes((uint)HostileByteCount);
		AssertRefusedWithoutReserving(serializer.Deserialize, bytes, seekable, true);
	}

	#endregion

	#region Reader

	/// <summary>The reader gives the bytes that the stream holds when it is asked for those or for more.</summary>
	[Test]
	public void ReaderGivesTheBytesThatTheStreamHolds([Values(0, 10, 70000, 300000)] int held, [Values(0, 1000)] int missing, [Values] bool seekable) {
		// The counts lie on both sides of the step in which the reader reserves for a stream of unknown length
		var data = Tools.Crypto.GenerateCryptographicallyRandomBytes(held);
		using var reader = ReaderOver(data, seekable);
		Assert.That(reader.ReadBytes((long)held + missing), Is.EqualTo(data));
	}

	/// <summary>The reader reserves no array for a count that the stream lacks, whether or not the stream knows its length.</summary>
	[Test]
	[NonParallelizable]
	public void ReaderDoesNotReserveACountThatTheStreamLacks([Values] bool seekable) {
		// Ten bytes are held and a quarter of a gigabyte is asked for
		var data = Tools.Crypto.GenerateCryptographicallyRandomBytes(10);
		using var reader = ReaderOver(data, seekable);
		var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
		var bytes = reader.ReadBytes(HostileByteCount);
		var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
		Assert.That(bytes, Is.EqualTo(data));
		Assert.That(allocated, Is.LessThan(AllocationCeiling));
	}

	/// <summary>The bytes of a key whose announced length the stream lacks are read without an array of that length.</summary>
	[Test]
	[NonParallelizable]
	public void KeyBytesAreNotReservedBeyondTheStream() {
		// Three bytes follow the announced length of the key
		var serializer = new KeyValuePairSerializer<string, string>(StringSerializer.UTF8, StringSerializer.UTF8, SizeDescriptorStrategy.UseUInt32);
		byte[] bytes = [.. EndianBitConverter.Little.GetBytes((uint)HostileByteCount), 1, 2, 3];
		using var reader = ReaderOver(bytes, true);
		var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
		var key = serializer.ReadKeyBytes(reader);
		var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
		Assert.That(key, Is.EqualTo(new byte[] { 1, 2, 3 }));
		Assert.That(allocated, Is.LessThan(AllocationCeiling));
	}

	#endregion

	#region Collections

	/// <summary>A collection of items of one size comes back as it was written, whatever its count and whether or not the stream knows its length.</summary>
	[Test]
	public void CollectionsRoundTrip([Values] CollectionKind kind, [Values(0, 1, 4096, 4097, 20000)] int count, [Values] bool seekable) {
		// The counts lie on both sides of the items that are reserved before a stream of unknown length has given any
		var items = Enumerable.Range(0, count).Select(x => (long)x).ToArray();
		var bytes = new ArraySerializer<long>(PrimitiveSerializer<long>.Instance, SizeDescriptorStrategy.UseUInt32).SerializeBytesLE(items);
		using var reader = ReaderOver(bytes, seekable);
		using var context = SerializationContext.New;
		Assert.That(ReaderOf(kind, PrimitiveSerializer<long>.Instance, SizeDescriptorStrategy.UseUInt32)(reader, context), Is.EqualTo(items));
	}

	/// <summary>A collection of items of differing sizes comes back as it was written.</summary>
	[Test]
	public void CollectionsOfStringsRoundTrip([Values] CollectionKind kind, [Values(0, 1, 4097, 20000)] int count, [Values] bool seekable) {
		// The strings differ in length, so no item tells the size of the next
		var items = Enumerable.Range(0, count).Select(x => new string('A', x % 7)).ToArray();
		var bytes = new ArraySerializer<string>(StringSerializer.UTF8, SizeDescriptorStrategy.UseUInt32).SerializeBytesLE(items);
		using var reader = ReaderOver(bytes, seekable);
		using var context = SerializationContext.New;
		Assert.That(ReaderOf(kind, StringSerializer.UTF8, SizeDescriptorStrategy.UseUInt32)(reader, context), Is.EqualTo(items));
	}

	/// <summary>An array that tells the context of itself before its items are read comes back as it was written.</summary>
	[Test]
	public void ArraysThatNotifyTheirActivationRoundTrip([Values(0, 1, 4097, 20000)] int count, [Values] bool seekable, [Values] bool sizedItems) {
		// Such an array exists in full before its first item, whether its items are of one size or not
		var items = Enumerable.Range(0, count).Select(x => new string('A', sizedItems ? 3 : x % 7)).ToArray();
		var serializer = new ArraySerializer<string>(StringSerializer.UTF8, SizeDescriptorStrategy.UseUInt32) { ShouldNotifyInstanceActivation = true };
		using var reader = ReaderOver(serializer.SerializeBytesLE(items), seekable);
		using var context = SerializationContext.New;
		Assert.That(serializer.Deserialize(reader, context), Is.EqualTo(items));
	}

	/// <summary>An enumerable is still read back as an array.</summary>
	[Test]
	public void EnumerablesAreReadBackAsArrays([Values] bool seekable) {
		// The count lies beyond the items that are reserved before a stream of unknown length has given any
		var items = Enumerable.Range(0, 5000).ToArray();
		var serializer = new EnumerableSerializer<int>(PrimitiveSerializer<int>.Instance, SizeDescriptorStrategy.UseUInt32);
		using var reader = ReaderOver(serializer.SerializeBytesLE(items), seekable);
		using var context = SerializationContext.New;
		var read = serializer.Deserialize(reader, context);
		Assert.That(read, Is.InstanceOf<int[]>());
		Assert.That(read, Is.EqualTo(items));
	}

	/// <summary>A stack that is longer than the items first reserved for it keeps its order.</summary>
	[Test]
	public void StacksKeepTheirOrder([Values] bool seekable) {
		// The last item pushed is the first that the stack gives
		var items = new Stack<int>(Enumerable.Range(0, 5000));
		var serializer = new StackSerializer<int>(PrimitiveSerializer<int>.Instance, SizeDescriptorStrategy.UseUInt32);
		using var reader = ReaderOver(serializer.SerializeBytesLE(items), seekable);
		using var context = SerializationContext.New;
		Assert.That(serializer.Deserialize(reader, context), Is.EqualTo(items));
	}

	/// <summary>A count beyond the items that follow it is refused, at once when the stream knows its length and otherwise when the stream ends.</summary>
	[Test]
	public void CountBeyondTheStreamIsRefused([Values] CollectionKind kind, [Values] bool seekable) {
		// Ten numbers follow a count of a thousand
		byte[] bytes = [.. EndianBitConverter.Little.GetBytes(1000U), .. new byte[10 * sizeof(long)]];
		var read = ReaderOf(kind, PrimitiveSerializer<long>.Instance, SizeDescriptorStrategy.UseUInt32);
		using var reader = ReaderOver(bytes, seekable);
		using var context = SerializationContext.New;
		Assert.That(() => read(reader, context), seekable ? Throws.InstanceOf<InvalidDataException>() : Throws.InstanceOf<EndOfStreamException>());
	}

	/// <summary>A count that nothing follows reserves no collection of that count, whether or not the stream knows its length.</summary>
	[Test]
	[NonParallelizable]
	public void AnnouncedCountIsNotReserved([Values] CollectionKind kind, [Values] bool seekable) {
		// The count is all that the stream holds
		var bytes = EndianBitConverter.Little.GetBytes((uint)HostileCount);
		AssertRefusedWithoutReserving(ReaderOf(kind, PrimitiveSerializer<long>.Instance, SizeDescriptorStrategy.UseUInt32), bytes, seekable, seekable);
	}

	/// <summary>A count of items of differing sizes that nothing follows reserves no collection of that count.</summary>
	[Test]
	[NonParallelizable]
	public void AnnouncedCountOfStringsIsNotReserved([Values] CollectionKind kind, [Values] bool seekable) {
		// Every string takes at least its own length descriptor, so the bytes that follow the count bound it
		var bytes = EndianBitConverter.Little.GetBytes((uint)HostileCount);
		var itemSerializer = new StringSerializer(Encoding.UTF8, SizeDescriptorStrategy.UseUInt32);
		AssertRefusedWithoutReserving(ReaderOf(kind, itemSerializer, SizeDescriptorStrategy.UseUInt32), bytes, seekable, seekable);
	}

	/// <summary>An array in a graph of references, which exists in full before its first item is read, is not reserved for a count the stream lacks.</summary>
	[Test]
	[NonParallelizable]
	public void AnnouncedCountInAReferenceGraphIsNotReserved() {
		// The graph is an array of one string, and each reference takes at least the byte that tells it from a null
		var itemSerializer = new ReferenceSerializer<string>(StringSerializer.UTF8);
		var serializer = new ReferenceSerializer<string[]>(new ArraySerializer<string>(itemSerializer, SizeDescriptorStrategy.UseUInt32));
		var bytes = serializer.SerializeBytesLE(["a"]);
		Assert.That(serializer.DeserializeBytesLE(bytes), Is.EqualTo(new[] { "a" }));

		// The count follows that byte of the array itself
		EndianBitConverter.Little.GetBytes((uint)HostileCount).CopyTo(bytes, 1);
		AssertRefusedWithoutReserving(serializer.Deserialize, bytes, true, true);
	}

	/// <summary>Items that take no bytes are read back in their announced count, since no stream length speaks against them.</summary>
	[Test]
	public void ItemsThatTakeNoBytesAreNotRefused([Values] CollectionKind kind, [Values] bool seekable) {
		// A hundred thousand items follow the count without a byte between them
		var itemSerializer = new NothingSerializer();
		var bytes = new ArraySerializer<int>(itemSerializer, SizeDescriptorStrategy.UseUInt32).SerializeBytesLE(new int[100000]);
		Assert.That(bytes, Has.Length.EqualTo(sizeof(uint)));
		using var reader = ReaderOver(bytes, seekable);
		using var context = SerializationContext.New;
		Assert.That(ReaderOf(kind, itemSerializer, SizeDescriptorStrategy.UseUInt32)(reader, context).Count(), Is.EqualTo(100000));
	}

	/// <summary>A count below zero is refused.</summary>
	[Test]
	public void NegativeCountIsRefused([Values] CollectionKind kind) {
		// The descriptor of eight bytes is the one that can hold a count below zero
		var bytes = EndianBitConverter.Little.GetBytes(-1L);
		var read = ReaderOf(kind, PrimitiveSerializer<long>.Instance, SizeDescriptorStrategy.UseULong);
		using var reader = ReaderOver(bytes, true);
		using var context = SerializationContext.New;
		Assert.That(() => read(reader, context), Throws.InstanceOf<InvalidDataException>());
	}

	#endregion

	/// <summary>Creates a reader over <paramref name="bytes"/> whose stream knows its length only when <paramref name="seekable"/> is set.</summary>
	private static EndianBinaryReader ReaderOver(byte[] bytes, bool seekable)
		=> new(EndianBitConverter.Little, seekable ? new MemoryStream(bytes) : new ForwardOnlyStream(bytes));

	/// <summary>Gives the read of the collection serializer of <paramref name="kind"/>, all of which read a count followed by the items.</summary>
	private static Func<EndianBinaryReader, SerializationContext, IEnumerable<T>> ReaderOf<T>(CollectionKind kind, IItemSerializer<T> itemSerializer,
	                                                                                           SizeDescriptorStrategy strategy)
		=> kind switch {
			CollectionKind.Array => new ArraySerializer<T>(itemSerializer, strategy).Deserialize,
			CollectionKind.List => new ListSerializer<T>(itemSerializer, strategy).Deserialize,
			CollectionKind.Enumerable => new EnumerableSerializer<T>(itemSerializer, strategy).Deserialize,
			_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
		};

	/// <summary>Asserts that reading <paramref name="bytes"/> fails and allocates far less than the stream announces.</summary>
	/// <param name="invalidData">Whether the failure is the refusal of the announced size, and not the end of the stream met while reading an item.</param>
	private static void AssertRefusedWithoutReserving(Func<EndianBinaryReader, SerializationContext, object> read, byte[] bytes, bool seekable, bool invalidData) {
		// The allocation is measured on this thread, which is the one that reads
		using var reader = ReaderOver(bytes, seekable);
		using var context = SerializationContext.New;
		var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
		Assert.That(() => read(reader, context), invalidData ? Throws.InstanceOf<InvalidDataException>() : Throws.InstanceOf<EndOfStreamException>());
		Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocatedBefore, Is.LessThan(AllocationCeiling));
	}

	#region Inner Types

	/// <summary>A serializer of numbers that writes nothing and states no size, as a serializer written outside the Framework may.</summary>
	private sealed class NothingSerializer : ItemSerializerBase<int> {
		/// <inheritdoc />
		public override long CalculateSize(SerializationContext context, int item) => 0;

		/// <inheritdoc />
		public override void Serialize(int item, EndianBinaryWriter writer, SerializationContext context) {
			// Nothing is written
		}

		/// <inheritdoc />
		public override int Deserialize(EndianBinaryReader reader, SerializationContext context) => 0;
	}

	#endregion
}
