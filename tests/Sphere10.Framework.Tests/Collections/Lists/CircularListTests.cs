// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Specifies the order of a <see cref="CircularList{TItem}"/> that overwrote its oldest items, and that a change stops a running enumeration.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class CircularListTests {

	[Test]
	public void EnumerationStartsAtTheOldestItem() {
		var list = new CircularList<int>(3);
		for (var item = 1; item <= 5; item++)
			list.Add(item);
		Assert.That(list, Is.EqualTo(new[] { 3, 4, 5 }));
	}

	/// <summary>
	/// Makes the next <c>MoveNext</c> of a running enumeration throw after any change of the list, from the first item and from the last.
	/// </summary>
	[Test]
	public void AChangeStopsARunningEnumeration([Values("Add", "AddWhenFull", "Update", "Clear")] string change, [Values] bool atLastItem) {
		// The enumeration stands on the first or the last of three items, in a list with room for a fourth unless the add is to overwrite the oldest
		var list = new CircularList<int>(change == "AddWhenFull" ? 3 : 4);
		for (var item = 1; item <= 3; item++)
			list.Add(item);
		using var enumerator = list.GetEnumerator();
		for (var moves = atLastItem ? 3 : 1; moves > 0; moves--)
			Assert.That(enumerator.MoveNext(), Is.True);

		// Change the list
		switch (change) {
			case "Add":
			case "AddWhenFull":
				list.Add(4);
				break;
			case "Update":
				list.Update(0, 9);
				break;
			default:
				list.Clear();
				break;
		}

		Assert.That(() => enumerator.MoveNext(), Throws.InvalidOperationException.With.Message.Contains("changed during enumeration"));
	}

}
