// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using System.IO;
using Sphere10.Framework.NUnit;
namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class StreamPagedListTests {

	[Test]
	public void EmptyString_Bug() {
		using var stream = new MemoryStream();
		using var streams = new ClusteredStreams(stream, reservedStreams: 1, autoLoad: true);
		using var clusteredStream = streams.OpenWrite(0);
		streams.AddBytes(new byte[256]);
		var serializer = new StringSerializer(Encoding.UTF8).AsReferenceSerializer().AsConstantSize(256);
		var size = serializer.ConstantSize;
		var list = new StreamPagedList<string>(serializer, clusteredStream, includeListHeader: false, autoLoad: true);
		list.Add("");
		Assert.That(list.Count, Is.EqualTo(1));
		var item = list.Read(0);
		Assert.That(item, Is.EqualTo(string.Empty));
	}

	[Test]
	public void Add_1([Values(1, 111)] int pageSize) {
		using var stream = new MemoryStream();
		var list = new StreamPagedList<string>(new StringSerializer(Encoding.UTF8), stream, pageSize);

		list.Add("item1");
		Assert.That(list.Count, Is.EqualTo(1));
	}

	[Test]
	public void Update_1([Values(1, 111)] int pageSize) {
		using var stream = new MemoryStream();
		var list = new StreamPagedList<string>(new StringSerializer(Encoding.UTF8), stream, pageSize);

		list.Add("item1");
		list.Update(0, "item2");

		Assert.That(list[0], Is.EqualTo("item2"));
	}

	[Test]
	public void Add_2([Values(1, 2, 111)] int pageSize) {
		using var stream = new MemoryStream();
		var list = new StreamPagedList<string>(new StringSerializer(Encoding.UTF8), stream, pageSize);

		list.Add("item1");
		list.Add("the second item");
		Assert.That(list.Count, Is.EqualTo(2));
	}

	[Test]
	public void Add_3([Values(1, 2, 111)] int pageSize) {
		using var stream = new MemoryStream();
		var list = new StreamPagedList<string>(new StringSerializer(Encoding.UTF8), stream, pageSize);

		list.Add("item1");
		list.AddRange("the second item", "33333333333333333333333333");
		Assert.That(list.Count, Is.EqualTo(3));
	}

	[Test]
	public void Read_1([Values(1, 2)] int pageSize) {
		using var stream = new MemoryStream();
		var list = new StreamPagedList<string>(new StringSerializer(Encoding.UTF8), stream, pageSize);

		list.Add("item1");
		Assert.That(list[0], Is.EqualTo("item1"));
	}

	[Test]
	public void Read_2([Values(1, 2)] int pageSize) {
		using var stream = new MemoryStream();
		var list = new StreamPagedList<string>(new StringSerializer(Encoding.UTF8), stream, pageSize);

		list.AddRange("item1", "item2");
		Assert.That(list[0], Is.EqualTo("item1"));
		Assert.That(list[1], Is.EqualTo("item2"));
	}

	[Test]
	public void FixedSize_Read_NoHeader() {
		StreamPagedList<int> list;
		using var stream = new MemoryStream();
		list = new StreamPagedList<int>(new PrimitiveSerializer<int>(), stream, includeListHeader: false);
		var added = new[] { 1, 2, 3, 4 };
		list.AddRange(added);
		var read = list.ReadRange(2, 2);
		Assert.That(read, Is.EqualTo(added[2..]));
	}

	[Test]
	public void FixedSize_Update() {
		using var stream = new MemoryStream();
		StreamPagedList<int> list = new StreamPagedList<int>(new PrimitiveSerializer<int>(), stream, includeListHeader: false);
		var added = new[] { 1, 2, 3, 4 };
		list.AddRange(added);
		var read = list.ReadRange(0, added.Length);

		list.UpdateRange(0, read);

		Assert.That(list, Is.EqualTo(added));
	}

	[Test]
	[TestCase(StreamPagedListType.Static, int.MaxValue)]
	[TestCase(StreamPagedListType.Dynamic, 12)]
	public void ReadItemRaw(StreamPagedListType type, int pageSize) {
		var random = new Random(31337);
		using var stream = new MemoryStream();
		var mappedList = new StreamPagedList<int>(type, new PrimitiveSerializer<int>(), stream, pageSize);

		mappedList.AddRange(random.NextInts(10));
		int read = mappedList.ReadItemBytes(1, 1, 3, out var span);

		Assert.That(span.Length, Is.EqualTo(read));
		Assert.That(span.Length, Is.EqualTo(3));
		Assert.That(span.ToArray(), Is.EqualTo(BitConverter.GetBytes(mappedList[1])[1..]));
	}

	[Test]
	public void ReadItemRawInvalidIndex() {
		var random = new Random(31337);
		using var stream = new MemoryStream();
		var mappedList = new StreamPagedList<int>(StreamPagedListType.Static, new PrimitiveSerializer<int>(), stream, int.MaxValue);

		mappedList.AddRange(random.NextInts(1));
		Assert.Throws<ArgumentOutOfRangeException>(() => mappedList.ReadItemBytes(5, 1, 1, out var span));

	}

	[Test]
	public void V1_Integration_SimpleRun([Values(1, 2, 3, 5)] int pageSize, [Values] StorageType storage) {

		using (CreateStream(storage, 14, out var stream)) {
			var list = new StreamPagedList<string>(new StringSerializer(Encoding.UTF8), stream, pageSize, autoLoad:true);

			var len0 = stream.Length;

			list.Add("test");
			Assert.That(list.Count, Is.EqualTo(1));
			Assert.That(list[0], Is.EqualTo("test"));

			var len1 = stream.Length;

			list.Add("test2");
			Assert.That(list.Count, Is.EqualTo(2));
			Assert.That(list[0], Is.EqualTo("test"));
			Assert.That(list[1], Is.EqualTo("test2"));

			var len2 = stream.Length;

			list.Add("test33");
			Assert.That(list.Count, Is.EqualTo(3));
			Assert.That(list[0], Is.EqualTo("test"));
			Assert.That(list[2], Is.EqualTo("test33"));
			Assert.That(list[1], Is.EqualTo("test2"));

			var len3 = stream.Length;

			// Illegal removes
			Assert.That(() => list.RemoveAt(0), Throws.Exception);
			Assert.That(() => list.RemoveAt(1), Throws.Exception);

			// Remove tip
			list.RemoveAt(2);
			Assert.That(list.Count, Is.EqualTo(2));
			Assert.That(list[0], Is.EqualTo("test"));
			Assert.That(list[1], Is.EqualTo("test2"));

			Assert.That(stream.Length, Is.EqualTo(len2));

			// Illegal remove
			Assert.That(() => list.RemoveAt(0), Throws.Exception);

			// Remove rest
			list.RemoveAt(1);
			Assert.That(list.Count, Is.EqualTo(1));
			Assert.That(list[0], Is.EqualTo("test"));

			Assert.That(stream.Length, Is.EqualTo(len1));

			list.RemoveAt(0);
			Assert.That(list.Count, Is.EqualTo(0));

			Assert.That(stream.Length, Is.EqualTo(len0));
		}
	}

	[Test]
	public void V1_IntegrationTests([Values(0, 1, 17, 1000, 2213)] int maxCapacity, [Values] bool includeListHeader) {
		using (var stream = new MemoryStream()) {
			var list = new StreamPagedList<int>(new PrimitiveSerializer<int>(), stream, includeListHeader: includeListHeader);
			AssertEx.ListIntegrationTest(list, maxCapacity, (rng, i) => rng.NextInts(i), mutateFromEndOnly: true);
		}
	}

	#region Dynamic pages

	/// <summary>Writes items of different sizes over several pages and reads them all back through a list opened again over the same bytes.</summary>
	[Test]
	public void Dynamic_Reopen_ReadsEveryItem([Values(1, 2, 3, 100)] int pageSize) {
		// Strings of growing length differ in size and fill several pages
		using var stream = new MemoryStream();
		var serializer = new StringSerializer(Encoding.UTF8);
		var items = Enumerable.Range(0, 25).Select(i => new string((char)('a' + i), i)).ToArray();
		new StreamPagedList<string>(StreamPagedListType.Dynamic, serializer, stream, pageSize).AddRange(items);

		// A list opened over the stored bytes reads every item back, by range and by enumeration
		var reopened = new StreamPagedList<string>(StreamPagedListType.Dynamic, serializer, stream, pageSize, autoLoad: true);
		Assert.That(reopened.Count, Is.EqualTo(items.Length));
		Assert.That(reopened.ReadRange(0, items.Length).ToArray(), Is.EqualTo(items));
		Assert.That(reopened.ToArray(), Is.EqualTo(items));
	}

	/// <summary>Reads back, through a list opened again over the same bytes, the items of a list whose header and pages are written in either byte order.</summary>
	[Test]
	public void Reopen_ReadsEveryItemInEitherByteOrder([Values] Endianness endianness, [Values] StreamPagedListType type) {
		// Strings of growing length fill several pages, and a constant-size list takes integers
		using var stream = new MemoryStream();
		if (type is StreamPagedListType.Dynamic) {
			var serializer = new StringSerializer(Encoding.UTF8);
			var items = Enumerable.Range(0, 25).Select(i => new string((char)('a' + i), i)).ToArray();
			new StreamPagedList<string>(type, serializer, stream, 3, endianness).AddRange(items);
			var reopened = new StreamPagedList<string>(type, serializer, stream, 3, endianness, autoLoad: true);
			Assert.That(reopened.ToArray(), Is.EqualTo(items));
		} else {
			var serializer = PrimitiveSerializer<int>.Instance;
			var items = Enumerable.Range(1000, 25).ToArray();
			new StreamPagedList<int>(type, serializer, stream, long.MaxValue, endianness).AddRange(items);
			var reopened = new StreamPagedList<int>(type, serializer, stream, long.MaxValue, endianness, autoLoad: true);
			Assert.That(reopened.ToArray(), Is.EqualTo(items));
		}
	}

	/// <summary>Appends to a dynamic list opened over stored pages, so that the new items follow the stored ones.</summary>
	[Test]
	public void Dynamic_Reopen_AppendsAfterStoredPages([Values(1, 2, 3, 100)] int pageSize) {
		// Store a first batch
		using var stream = new MemoryStream();
		var serializer = new StringSerializer(Encoding.UTF8);
		var first = Enumerable.Range(0, 7).Select(i => $"first {i}").ToArray();
		var second = Enumerable.Range(0, 9).Select(i => $"second item {i}").ToArray();
		new StreamPagedList<string>(StreamPagedListType.Dynamic, serializer, stream, pageSize).AddRange(first);

		// Append a second batch through a list opened over the stored bytes
		new StreamPagedList<string>(StreamPagedListType.Dynamic, serializer, stream, pageSize, autoLoad: true).AddRange(second);

		// A third opening reads both batches in order
		var reopened = new StreamPagedList<string>(StreamPagedListType.Dynamic, serializer, stream, pageSize, autoLoad: true);
		Assert.That(reopened.ToArray(), Is.EqualTo(first.Concat(second).ToArray()));
	}

	/// <summary>Reads several items of one page of a dynamic list as a range and by enumeration.</summary>
	[Test]
	public void Dynamic_ReadRange_ReturnsEveryItemOfAPage() {
		// Three items fit on one page
		using var stream = new MemoryStream();
		var list = new StreamPagedList<string>(StreamPagedListType.Dynamic, new StringSerializer(Encoding.UTF8), stream, 10);
		list.AddRange("one", "two", "three");

		// The range and the enumeration both return all three
		Assert.That(list.ReadRange(0, 3).ToArray(), Is.EqualTo(new[] { "one", "two", "three" }));
		Assert.That(list.ToArray(), Is.EqualTo(new[] { "one", "two", "three" }));
	}

	/// <summary>Appends to a dynamic list after removing items from its end, so that the next page begins where the remaining items end.</summary>
	[Test]
	public void Dynamic_AppendAfterRemovingFromTheEnd([Values(2, 3, 100)] int pageSize) {
		// Remove the last two of five items
		using var stream = new MemoryStream();
		var serializer = new StringSerializer(Encoding.UTF8);
		var list = new StreamPagedList<string>(StreamPagedListType.Dynamic, serializer, stream, pageSize);
		list.AddRange("alpha", "beta", "gamma", "delta", "epsilon");
		list.RemoveRange(3, 2);

		// Append enough items to start further pages, and read everything back, also after a reopen
		var expected = new[] { "alpha", "beta", "gamma", "zeta", "eta", "theta", "iota" };
		list.AddRange(expected.Skip(3));
		Assert.That(list.ToArray(), Is.EqualTo(expected));
		var reopened = new StreamPagedList<string>(StreamPagedListType.Dynamic, serializer, stream, pageSize, autoLoad: true);
		Assert.That(reopened.ToArray(), Is.EqualTo(expected));
	}

	/// <summary>Reads an item of a dynamic list while an enumeration holds the same page.</summary>
	[Test]
	public void Dynamic_ReadDuringEnumeration() {
		// Four items fit on one page
		using var stream = new MemoryStream();
		var list = new StreamPagedList<string>(StreamPagedListType.Dynamic, new StringSerializer(Encoding.UTF8), stream, 10);
		list.AddRange("a", "bb", "ccc", "dddd");

		// Each step of the page enumeration reads the first item again (foreach, since LINQ would read through the indexer)
		var items = new List<string>();
		var firsts = new List<string>();
		foreach (var item in list) {
			items.Add(item);
			firsts.Add(list[0]);
		}

		// The enumeration still yields every item, and every nested read the first
		Assert.That(items, Is.EqualTo(new[] { "a", "bb", "ccc", "dddd" }));
		Assert.That(firsts, Is.All.EqualTo("a"));
	}

	#endregion

	public enum StorageType {
		MemoryStream,
		MemoryBuffer,
		BinaryFile_1Page_1InMem,
		BinaryFile_2Page_1InMem,
		BinaryFile_10Page_5InMem,
		TransactionalBinaryFile_1Page_1InMem,
		TransactionalBinaryFile_2Page_1InMem,
		TransactionalBinaryFile_10Page_5InMem
	}


	private IDisposable CreateStream(StorageType storageType, int estimatedMaxByteSize, out Stream stream) {
		var disposables = new Disposables();

		switch (storageType) {
			case StorageType.MemoryStream:
				stream = new MemoryStream();
				break;
			case StorageType.MemoryBuffer:
				stream = new ExtendedMemoryStream(new MemoryBuffer(), true);
				break;
			case StorageType.BinaryFile_1Page_1InMem:
				var tmpFile = Tools.FileSystem.GetTempFileName(false);
				stream = new ExtendedMemoryStream(new FileMappedBuffer(PagedFileDescriptor.From( tmpFile, Math.Max(1, estimatedMaxByteSize), 1 * Math.Max(1, estimatedMaxByteSize))), true);
				disposables.Add(stream);
				disposables.Add(Tools.Scope.ExecuteOnDispose(() => File.Delete(tmpFile)));
				break;
			case StorageType.BinaryFile_2Page_1InMem:
				tmpFile = Tools.FileSystem.GetTempFileName(false);
				stream = new ExtendedMemoryStream(new FileMappedBuffer(PagedFileDescriptor.From(tmpFile, Math.Max(1, estimatedMaxByteSize / 2), 2 * Math.Max(1, estimatedMaxByteSize / 2))), true);
				disposables.Add(stream);
				disposables.Add(Tools.Scope.ExecuteOnDispose(() => File.Delete(tmpFile)));
				break;
			case StorageType.BinaryFile_10Page_5InMem:
				tmpFile = Tools.FileSystem.GetTempFileName(false);
				stream = new ExtendedMemoryStream(new FileMappedBuffer(PagedFileDescriptor.From(tmpFile, Math.Max(1, estimatedMaxByteSize / 10), 5 * Math.Max(1, estimatedMaxByteSize / 10))), true);
				disposables.Add(stream);
				disposables.Add(Tools.Scope.ExecuteOnDispose(() => File.Delete(tmpFile)));
				break;
			case StorageType.TransactionalBinaryFile_1Page_1InMem:
				var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
				var fileName = Path.Combine(baseDir, "File.dat");
				stream = new ExtendedMemoryStream(new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, baseDir, Math.Max(1, estimatedMaxByteSize), 1 * Math.Max(1, estimatedMaxByteSize))), true);
				disposables.Add(stream);
				disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir)));
				break;
			case StorageType.TransactionalBinaryFile_2Page_1InMem:
				baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
				fileName = Path.Combine(baseDir, "File.dat");
				stream = new ExtendedMemoryStream(new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, baseDir, Math.Max(1, estimatedMaxByteSize / 2), 2 * Math.Max(1, estimatedMaxByteSize / 2))), true);
				disposables.Add(stream);
				disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir)));
				break;

			case StorageType.TransactionalBinaryFile_10Page_5InMem:
				baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
				fileName = Path.Combine(baseDir, "File.dat");
				stream = new ExtendedMemoryStream(new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, baseDir, Math.Max(1, estimatedMaxByteSize / 10), 5 * Math.Max(1, estimatedMaxByteSize / 10))), true);
				disposables.Add(stream);
				disposables.Add(Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir)));
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(storageType), storageType, null);
		}
		return disposables;
	}
}

