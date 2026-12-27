// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Holds the constant size that <see cref="ReferenceSerializer{TItem}"/> reports against the bytes it writes. It writes a discriminator byte before
/// every item, a null as that byte alone and a repeated instance as an index, so it has a constant size only when it can write neither.
/// </summary>
[TestFixture]
[Parallelizable]
public class ReferenceSerializerSizeTests {
	// The bytes of the fixed-size key that the reference serializers wrap
	private const int KeyLength = 8;

	/// <summary>A reference serializer that may write a null or a reference does not claim a constant size.</summary>
	[Test]
	public void SerializerThatWritesNullsOrReferencesIsNotConstantSize(
		[Values(ReferenceSerializerMode.Default, ReferenceSerializerMode.SupportNull, ReferenceSerializerMode.SupportContextReferences,
			ReferenceSerializerMode.SupportExternalReferences)]
		ReferenceSerializerMode mode) {
		// A null takes one byte and a reference an index, so no one size fits every item
		var serializer = new ReferenceSerializer<byte[]>(new ConstantSizeByteArraySerializer(KeyLength), mode);
		Assert.That(serializer.IsConstantSize, Is.False);
		Assert.That(serializer.ConstantSize, Is.EqualTo(-1));
	}

	/// <summary>A null is written as one byte and a value as that byte and the value, which is why the two cannot share a constant size.</summary>
	[Test]
	public void NullAndValueTakeDifferentSizes() {
		// The sizes are those of the bytes written
		var serializer = new ReferenceSerializer<byte[]>(new ConstantSizeByteArraySerializer(KeyLength), ReferenceSerializerMode.SupportNull);
		Assert.That(serializer.SerializeToBytes(null, Endianness.LittleEndian), Has.Length.EqualTo(sizeof(byte)));
		Assert.That(serializer.SerializeToBytes(new byte[KeyLength], Endianness.LittleEndian), Has.Length.EqualTo(sizeof(byte) + KeyLength));
	}

	/// <summary>A reference serializer that writes neither nulls nor references has a constant size, which counts its discriminator byte.</summary>
	[Test]
	public void SerializerOfValuesOnlyCountsItsDiscriminator() {
		// Every item is the discriminator and a value of the inner serializer's constant size
		var serializer = new ReferenceSerializer<byte[]>(new ConstantSizeByteArraySerializer(KeyLength), ReferenceSerializerMode.None);
		var item = new byte[KeyLength];
		Assert.That(serializer.IsConstantSize, Is.True);
		Assert.That(serializer.ConstantSize, Is.EqualTo(sizeof(byte) + KeyLength));
		Assert.That(serializer.CalculateSize(item), Is.EqualTo(serializer.ConstantSize));
		Assert.That(serializer.SerializeToBytes(item, Endianness.LittleEndian), Has.Length.EqualTo(serializer.ConstantSize));
	}

	/// <summary>A variable-size inner serializer leaves the reference serializer variable in every mode.</summary>
	[Test]
	public void SerializerOfVariableValuesIsNotConstantSize([Values] bool supportsNull) {
		// A string has no constant size to add the discriminator to
		var mode = supportsNull ? ReferenceSerializerMode.SupportNull : ReferenceSerializerMode.None;
		var serializer = new ReferenceSerializer<string>(new StringSerializer(), mode);
		Assert.That(serializer.IsConstantSize, Is.False);
		Assert.That(serializer.ConstantSize, Is.EqualTo(-1));
	}

	/// <summary>A composite does not claim a constant size through a member that may be written as a null.</summary>
	[Test]
	public void CompositeWithANullableReferenceMemberIsNotConstantSize() {
		// The member is one byte when it is null and nine when it is not
		var serializer = SerializerBuilder
			.For<KeyHolder>()
			.Serialize(x => x.Key, new ConstantSizeByteArraySerializer(KeyLength).AsReferenceSerializer())
			.Build();
		Assert.That(serializer.IsConstantSize, Is.False);
		Assert.That(serializer.SerializeToBytes(new KeyHolder(), Endianness.LittleEndian), Has.Length.EqualTo(sizeof(byte)));
		Assert.That(serializer.SerializeToBytes(new KeyHolder { Key = new byte[KeyLength] }, Endianness.LittleEndian), Has.Length.EqualTo(sizeof(byte) + KeyLength));
	}

	/// <summary>A composite of fixed-size members that are not wrapped keeps its constant size.</summary>
	[Test]
	public void CompositeOfFixedMembersIsConstantSize() {
		// Nothing but the key's bytes is written
		var serializer = SerializerBuilder
			.For<KeyHolder>()
			.Serialize(x => x.Key, new ConstantSizeByteArraySerializer(KeyLength))
			.Build();
		var item = new KeyHolder { Key = new byte[KeyLength] };
		Assert.That(serializer.IsConstantSize, Is.True);
		Assert.That(serializer.ConstantSize, Is.EqualTo(KeyLength));
		Assert.That(serializer.SerializeToBytes(item, Endianness.LittleEndian), Has.Length.EqualTo(KeyLength));
	}

	/// <summary>A tuple does not claim a constant size through an item that may be written as a null.</summary>
	[Test]
	public void TupleWithANullableReferenceItemIsNotConstantSize() {
		// The first item is one byte when it is null and nine when it is not
		var serializer = new ValueTupleSerializer<byte[], int>(new ConstantSizeByteArraySerializer(KeyLength).AsReferenceSerializer(), PrimitiveSerializer<int>.Instance);
		Assert.That(serializer.IsConstantSize, Is.False);
		Assert.That(serializer.SerializeToBytes((null, 1), Endianness.LittleEndian), Has.Length.EqualTo(sizeof(byte) + sizeof(int)));
		Assert.That(serializer.SerializeToBytes((new byte[KeyLength], 1), Endianness.LittleEndian), Has.Length.EqualTo(sizeof(byte) + KeyLength + sizeof(int)));
	}

	/// <summary>The padding wrapper stays constant size, and writes a null and a value in the same count of bytes.</summary>
	[Test]
	public void PaddedReferenceSerializerKeepsItsConstantSize() {
		// The wrapper pads a null to the size of a value
		var serializer = new ConstantSizeReferenceTypeSerializer<byte[]>(
			new ReferenceSerializer<byte[]>(new ConstantSizeByteArraySerializer(KeyLength), ReferenceSerializerMode.SupportNull)
		);
		Assert.That(serializer.IsConstantSize, Is.True);
		Assert.That(serializer.ConstantSize, Is.EqualTo(sizeof(byte) + KeyLength));
		Assert.That(serializer.SerializeToBytes(null, Endianness.LittleEndian), Has.Length.EqualTo(serializer.ConstantSize));
		Assert.That(serializer.SerializeToBytes(new byte[KeyLength], Endianness.LittleEndian), Has.Length.EqualTo(serializer.ConstantSize));
	}

	/// <summary>The extension that makes a nullable serializer constant size gives one that is.</summary>
	[Test]
	public void NullableConstantSizeExtensionGivesAConstantSizeSerializer() {
		// The extension wraps a reference serializer in the padding wrapper
		var serializer = new ConstantSizeByteArraySerializer(KeyLength).AsNullableConstantSize();
		Assert.That(serializer.IsConstantSize, Is.True);
		Assert.That(serializer.ConstantSize, Is.EqualTo(sizeof(byte) + KeyLength));
	}

	/// <summary>Holds one fixed-size key that may be absent.</summary>
	public sealed class KeyHolder {
		/// <summary>The key, of <see cref="KeyLength"/> bytes when it is present.</summary>
		public byte[] Key { get; set; }
	}
}
