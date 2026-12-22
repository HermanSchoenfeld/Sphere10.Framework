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
using NUnit.Framework;
using StorageType = Sphere10.Framework.Tests.PagedBufferInsertRemoveTests.StorageType;

namespace Sphere10.Framework.Tests;

/// <summary>Specifies the span operations that paged byte buffers share, including moves longer than one copy block.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class PagedBufferImplementationHelperTests {
	// Longer than three copy blocks, so that moving the bytes after an insert or remove takes several overlapping blocks
	private const int Length = 3 * Sphere10FrameworkDefaults.DefaultBufferOperationBlockSize + 123;
	private const int Inside = 5000;
	private const int MoreThanABlock = Sphere10FrameworkDefaults.DefaultBufferOperationBlockSize + 7232;

	private static readonly (int Start, int Count)[] ReadRanges = { (0, 1000), (10, 990), (99, 1), (1, 9) };

	[Test]
	public void ReadSpanMatchesTheInput([ValueSource(nameof(ReadRanges))] (int Start, int Count) range, [Values(1, 2, 100)] int maxOpenPages) {
		var input = new Random(31337).NextBytes(1000);
		using var buffer = new MemoryPagedBuffer(10, 10 * maxOpenPages);
		buffer.AddRange(input.AsSpan());
		Assert.That(buffer.ReadSpan(range.Start, range.Count).ToArray(), Is.EqualTo(input[range.Start..(range.Start + range.Count)]));
	}

	[Test]
	public void MovesLongerThanABlockKeepEveryByte([Values(StorageType.MemoryPaged, StorageType.Transactional)] StorageType storage,
		[Values(1000, 4096, 65536)] int pageSize, [Values(1, 3, 100)] int maxOpenPages, [Values] Move move) {
		var random = new Random(31337);
		var expected = new List<byte>(random.NextBytes(Length));
		using var cleanup = PagedBufferInsertRemoveTests.CreateBuffer(storage, pageSize, maxOpenPages * (long)pageSize, out var buffer);
		buffer.AddRange(expected.ToArray().AsSpan());
		switch (move) {
			case Move.InsertOneByteAtTheStart:
				buffer.InsertRange(0, new byte[] { 255 }.AsSpan());
				expected.Insert(0, 255);
				break;
			case Move.InsertMoreThanABlockInside:
				var items = random.NextBytes(MoreThanABlock);
				buffer.InsertRange(Inside, items.AsSpan());
				expected.InsertRange(Inside, items);
				break;
			case Move.RemoveOneByteAtTheStart:
				buffer.RemoveRange(0, 1);
				expected.RemoveAt(0);
				break;
			case Move.RemoveMoreThanABlockInside:
				buffer.RemoveRange(Inside, MoreThanABlock);
				expected.RemoveRange(Inside, MoreThanABlock);
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(move));
		}
		Assert.That(buffer.Count, Is.EqualTo(expected.Count));
		Assert.That(buffer.ReadRange(0, buffer.Count).ToArray(), Is.EqualTo(expected.ToArray()));
	}

	#region Inner Types

	/// <summary>Inserts and removes whose following bytes take more than one block to move.</summary>
	public enum Move {
		InsertOneByteAtTheStart,
		InsertMoreThanABlockInside,
		RemoveOneByteAtTheStart,
		RemoveMoreThanABlockInside
	}

	#endregion
}
