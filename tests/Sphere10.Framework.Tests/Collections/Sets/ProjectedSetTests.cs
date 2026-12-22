// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Runs the shared set tests over a <see cref="ProjectedSet{T, TProjection}"/> of items kept as their serialized bytes in a <see cref="HashSet{T}"/>.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ProjectedSetTests : SetTestsBase {

	/// <summary>Copies the projected items after the given index, and refuses an array without room for them.</summary>
	[Test]
	public void CopyToChecksRoom() {
		// Two items fit after the first slot of a three-slot array
		using (CreateSet<int>(null, out var set)) {
			set.Add(1);
			set.Add(2);
			var array = new int[3];
			set.CopyTo(array, 1);
			Assert.That(array[0], Is.EqualTo(0));
			Assert.That(array[1..], Is.EquivalentTo(new[] { 1, 2 }));
			Assert.That(() => set.CopyTo(array, 2), Throws.ArgumentException);
		}
	}

	/// <summary>Projects items to and from their default serialization, kept in a hash set that compares bytes.</summary>
	protected override IDisposable CreateSet<TValue>(IEqualityComparer<TValue> comparer, out ISet<TValue> set) {
		// Equal items serialize to equal bytes, so the byte set decides membership
		var serializer = ItemSerializer<TValue>.Default;
		var source = new HashSet<byte[]>(ByteArrayEqualityComparer.Instance);
		set = new ProjectedSet<byte[], TValue>(
			source,
			bytes => serializer.DeserializeBytes(bytes, Sphere10FrameworkDefaults.Endianness),
			item => serializer.SerializeToBytes(item, Sphere10FrameworkDefaults.Endianness),
			comparer
		);
		return Disposables.None;
	}
}
