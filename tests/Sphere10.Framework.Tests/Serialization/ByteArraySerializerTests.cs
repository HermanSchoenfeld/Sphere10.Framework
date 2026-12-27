// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>
/// Tests that <see cref="ByteArraySerializer"/> reads what it wrote, and that a length the stream does not hold is refused without the array it
/// announces being allocated.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ByteArraySerializerTests {

	/// <summary>An array comes back as it was written, from a stream that knows its length and from one that does not.</summary>
	[Test]
	public void ArraysRoundTrip([Values(0, 1, 255, 70000, 300000)] int length, [Values] bool seekable, [Values] SizeDescriptorStrategy strategy) {
		// A length that the size descriptor cannot hold is no case of this test
		Assume.That(strategy != SizeDescriptorStrategy.UseByte || length <= byte.MaxValue);
		Assume.That(strategy != SizeDescriptorStrategy.UseUInt16 || length <= ushort.MaxValue);
		var serializer = new ByteArraySerializer(strategy);
		var item = Tools.Crypto.GenerateCryptographicallyRandomBytes(length);
		var bytes = serializer.SerializeBytesLE(item);

		// The stream that cannot seek also gives its bytes a few at a time, as a network stream does
		using var stream = seekable ? new MemoryStream(bytes) : new ForwardOnlyStream(bytes);
		using var reader = new EndianBinaryReader(EndianBitConverter.Little, stream);
		using var context = SerializationContext.New;
		Assert.That(serializer.Deserialize(reader, context), Is.EqualTo(item));
	}

	/// <summary>A length beyond the bytes that follow it is refused, whether or not the stream knows its length.</summary>
	[Test]
	public void LengthBeyondTheStreamIsRefused([Values] bool seekable) {
		// Ten bytes follow a length of a thousand
		var serializer = new ByteArraySerializer(SizeDescriptorStrategy.UseUInt32);
		byte[] bytes = [.. EndianBitConverter.Little.GetBytes(1000U), .. new byte[10]];
		using var stream = seekable ? new MemoryStream(bytes) : new ForwardOnlyStream(bytes);
		using var reader = new EndianBinaryReader(EndianBitConverter.Little, stream);
		using var context = SerializationContext.New;
		Assert.That(() => serializer.Deserialize(reader, context), Throws.InstanceOf<InvalidDataException>());
	}

	/// <summary>A length of two gigabytes that nothing follows allocates no array of that length, whether or not the stream knows its length.</summary>
	[Test]
	[NonParallelizable]
	public void AnnouncedLengthIsNotAllocated([Values] bool seekable) {
		// The length is the largest an array can have, and the stream ends after it
		var serializer = new ByteArraySerializer(SizeDescriptorStrategy.UseUInt32);
		var bytes = EndianBitConverter.Little.GetBytes((uint)Array.MaxLength);
		using var stream = seekable ? new MemoryStream(bytes) : new ForwardOnlyStream(bytes);
		using var reader = new EndianBinaryReader(EndianBitConverter.Little, stream);
		using var context = SerializationContext.New;

		// The refusal costs this thread far less memory than the array would
		var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
		Assert.That(() => serializer.Deserialize(reader, context), Throws.InstanceOf<InvalidDataException>());
		Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocatedBefore, Is.LessThan(16 * 1024 * 1024));
	}
}
