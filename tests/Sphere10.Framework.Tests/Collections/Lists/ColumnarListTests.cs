// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using NUnit.Framework;
using Sphere10.Framework.NUnit;

namespace Sphere10.Framework.Tests;

public class ColumnarListTests {

	private class TestItem {
		private int _field;

		public string Property { get; set; }

		public static TestItem GenRandom(Random rng) {
			var item = new TestItem();
			item._field = rng.Next();
			item.Property = rng.NextString(rng.Next(0, 10));
			return item;
		}

		public object[] ToObjectArray() => new object[] { _field, Property };
	}


	private static object[][] Gen(Random rng, int quantity)
		=> Enumerable.Range(0, quantity).Select(x => TestItem.GenRandom(rng).ToObjectArray()).ToArray();

	[Test]
	[Pairwise]
	public void IntegrationTests([Values(0, 1, 793, 2000)] int maxCapacity) {
		var columnarList = new ColumnarList(new ExtendedList<object>(), new ExtendedList<object>());
		AssertEx.ListIntegrationTest<object[]>(columnarList, maxCapacity, Gen, itemComparer: new ArrayEqualityComparer<object>());
	}

	/// <summary>
	/// Makes the next <c>MoveNext</c> of a running enumeration throw after any change of the rows, from the first row and from the last.
	/// </summary>
	[Test]
	public void AChangeStopsARunningEnumeration(
		[Values("Add", "Insert", "Update", "RemoveAt", "RemoveRange", "Clear")] string change, [Values] bool atLastRow) {
		// The enumeration stands on the first or the last of three rows
		var list = new ColumnarList(new ExtendedList<object>(), new ExtendedList<object>());
		list.AddRange(Gen(new Random(31337), 3));
		var row = Gen(new Random(1), 1)[0];
		using var enumerator = list.GetEnumerator();
		for (var moves = atLastRow ? 3 : 1; moves > 0; moves--)
			Assert.That(enumerator.MoveNext(), Is.True);

		// Change the rows
		switch (change) {
			case "Add":
				list.Add(row);
				break;
			case "Insert":
				list.Insert(0, row);
				break;
			case "Update":
				list.Update(0, row);
				break;
			case "RemoveAt":
				list.RemoveAt(2);
				break;
			case "RemoveRange":
				list.RemoveRange(1, 2);
				break;
			default:
				list.Clear();
				break;
		}

		Assert.That(() => enumerator.MoveNext(), Throws.InvalidOperationException);
	}
}

