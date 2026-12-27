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
using System.Text;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Tests <see cref="IItemSizer.MinimumSize"/>, by which a reader refuses a count of items that a stream cannot hold. A minimum above the size of some
/// item would make valid data unreadable, so each serializer that states one is held against the smallest item it writes.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class MinimumSizeTests {

	/// <summary>A serializer with a length descriptor takes at least that descriptor, which is all that its empty item takes.</summary>
	[Test]
	public void LengthPrefixedSerializersTakeTheirDescriptor([Values] SizeDescriptorStrategy strategy) {
		// The empty string, byte array, array and list are the smallest items of their serializers
		var descriptorSize = new SizeDescriptorSerializer(strategy).CalculateSize(0L);
		AssertMinimumIsTheSizeOf(new StringSerializer(Encoding.UTF8, strategy), string.Empty, descriptorSize);
		AssertMinimumIsTheSizeOf(new ByteArraySerializer(strategy), Array.Empty<byte>(), descriptorSize);
		AssertMinimumIsTheSizeOf(new ArraySerializer<int>(PrimitiveSerializer<int>.Instance, strategy), Array.Empty<int>(), descriptorSize);
		AssertMinimumIsTheSizeOf(new ListSerializer<int>(PrimitiveSerializer<int>.Instance, strategy), new List<int>(), descriptorSize);
	}

	/// <summary>A serializer of items of one size takes that size.</summary>
	[Test]
	public void ConstantSizeSerializersTakeTheirSize() {
		// Every item of these serializers takes the same bytes
		AssertMinimumIsTheSizeOf(PrimitiveSerializer<long>.Instance, 0L, sizeof(long));
		AssertMinimumIsTheSizeOf(new GuidSerializer(), Guid.Empty, 16);
	}

	/// <summary>A reference takes at least the byte that tells it from a null, which is all that a null takes.</summary>
	[Test]
	public void ReferencesTakeTheirDiscriminator() {
		// The inner serializer is one of constant size, whose size a null does not take
		AssertMinimumIsTheSizeOf(new ReferenceSerializer<string>(StringSerializer.UTF8), null, sizeof(byte));
		AssertMinimumIsTheSizeOf(new ReferenceSerializer<byte[]>(new ConstantSizeByteArraySerializer(32)), null, sizeof(byte));
	}

	/// <summary>A composite takes at least the sum of what its members take.</summary>
	[Test]
	public void CompositesTakeTheSumOfTheirMembers() {
		// The smallest item has a null reference and numbers of fixed size
		var factory = new SerializerFactory(SerializerFactory.Default).RegisterAutoBuild<Sample>();
		var serializer = factory.GetPureSerializer<Sample>();
		Assert.That(serializer, Is.InstanceOf<CompositeSerializer<Sample>>());
		AssertMinimumIsTheSizeOf(serializer, new Sample(), sizeof(int) + sizeof(long) + sizeof(byte));
	}

	/// <summary>A serializer that states no minimum has one of zero, which refuses nothing.</summary>
	[Test]
	public void UnstatedMinimumIsZero() {
		// A decorator does not pass on the minimum of the serializer it wraps, because it may write less
		Assert.That(new NullableSerializer<int>(PrimitiveSerializer<int>.Instance).MinimumSize, Is.Zero);
		Assert.That(new ItemSerializerDecorator<long>(PrimitiveSerializer<long>.Instance).MinimumSize, Is.Zero);
		Assert.That(((IItemSizer)new ActionItemSizer<int>(_ => 4)).MinimumSize, Is.Zero);
	}

	/// <summary>The reader tells the bytes left in a stream that knows its length, and tells nothing of one that does not.</summary>
	[Test]
	public void ReaderTellsTheBytesLeftWhenTheStreamKnowsItsLength() {
		// Three of ten bytes are read before the reader is asked
		using var seekable = new EndianBinaryReader(EndianBitConverter.Little, new MemoryStream(new byte[10]));
		seekable.ReadBytes(3);
		Assert.That(seekable.TryGetBytesLeft(out var bytesLeft), Is.True);
		Assert.That(bytesLeft, Is.EqualTo(7));
		using var forwardOnly = new EndianBinaryReader(EndianBitConverter.Little, new ForwardOnlyStream(new byte[10]));
		Assert.That(forwardOnly.TryGetBytesLeft(out _), Is.False);
	}

	/// <summary>The count that may be reserved is the announced one only when the stream vouches for it.</summary>
	[Test]
	public void ReservableCountFollowsWhatTheStreamVouchesFor() {
		// A count of ten thousand is followed by that many bytes
		var sizeSerializer = new SizeDescriptorSerializer(SizeDescriptorStrategy.UseUInt32);
		byte[] bytes = [.. EndianBitConverter.Little.GetBytes(10000U), .. new byte[10000]];
		Assert.That(ReadCount(1, true), Is.EqualTo((10000, 10000)), "Items of one byte fit the bytes left");
		Assert.That(ReadCount(0, true), Is.EqualTo((10000, SizeDescriptorSerializer.UnvouchedReservation)), "No minimum vouches for nothing");
		Assert.That(ReadCount(1, false), Is.EqualTo((10000, SizeDescriptorSerializer.UnvouchedReservation)), "An unknown length vouches for nothing");
		Assert.That(() => ReadCount(2, true), Throws.InstanceOf<InvalidDataException>(), "Items of two bytes do not fit the bytes left");

		// Reads the count anew, from a stream that knows its length or from one that does not
		(long Count, long Reservable) ReadCount(long minimumItemSize, bool seekable) {
			// Each read starts at the count
			using var reader = new EndianBinaryReader(EndianBitConverter.Little, seekable ? new MemoryStream(bytes) : new ForwardOnlyStream(bytes));
			using var context = SerializationContext.New;
			var count = sizeSerializer.DeserializeCount(reader, context, minimumItemSize, out var reservable);
			return (count, reservable);
		}
	}

	/// <summary>Asserts that <paramref name="smallest"/> takes <paramref name="expected"/> bytes and that the serializer states those as its minimum.</summary>
	private static void AssertMinimumIsTheSizeOf<T>(IItemSerializer<T> serializer, T smallest, long expected) {
		// A minimum above the size of the smallest item would refuse valid data
		Assert.That(serializer.CalculateSize(smallest), Is.EqualTo(expected));
		Assert.That(serializer.MinimumSize, Is.EqualTo(expected));
	}

	#region Inner Types

	/// <summary>An object with members of fixed size and a reference.</summary>
	public class Sample {
		/// <summary>A number of four bytes.</summary>
		public int Number { get; set; }

		/// <summary>A number of eight bytes.</summary>
		public long Large { get; set; }

		/// <summary>A reference, which is null in the smallest sample.</summary>
		public string Name { get; set; }
	}

	#endregion
}
