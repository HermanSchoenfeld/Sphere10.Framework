// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests.ObjectSpaces;

/// <summary>A space takes its lock for each operation and belongs to no thread.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ThreadSwitchTests {

	/// <summary>
	/// Every call of a file space's life comes from a thread of its own, which has ended before the next call: opening, adding, committing,
	/// finding, changing, deleting, rolling back and disposing.
	/// </summary>
	[Test]
	public void FileSpace_IsUsedFromAnotherThreadForEachCall([Values] bool collects, [Values] bool isMerkleized) {
		// Open the space and fill it
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var file = Path.Combine(folder, "space.db");
		var space = OnAnotherThread(() => OpenFile(file, collects, isMerkleized));
		for (var number = 0; number < 50; number++) {
			var item = new Item { Name = $"item {number}", Value = number };
			OnAnotherThread(() => space.AcceptNew(item));
		}
		OnAnotherThread(space.Commit);

		// Change one object and delete another, and take back a later change
		var changed = OnAnotherThread(() => space.Get((Item item) => item.Name, "item 7"));
		changed.Value = 700;
		OnAnotherThread(() => space.Delete(space.Get((Item item) => item.Name, "item 8")));
		OnAnotherThread(space.Commit);
		OnAnotherThread(() => space.Get((Item item) => item.Name, "item 9").Value = 900);
		OnAnotherThread(space.Flush);
		OnAnotherThread(space.Rollback);
		Assert.That(OnAnotherThread(() => space.Get((Item item) => item.Name, "item 9").Value), Is.EqualTo(9));
		Assert.That(OnAnotherThread(() => space.Count<Item>()), Is.EqualTo(49));
		OnAnotherThread(space.Dispose);

		// The file holds what was committed
		using var again = OpenFile(file, collects, isMerkleized);
		Assert.That(again.GetAll<Item>().Count(), Is.EqualTo(49));
		Assert.That(again.Get((Item item) => item.Name, "item 7").Value, Is.EqualTo(700));
	}

	/// <summary>An asynchronous method keeps a space open while it awaits, and goes on with it wherever it continues.</summary>
	[Test]
	public async Task FileSpace_StaysOpenAcrossAnAwait() {
		// Open the space, and continue on a thread that did not open it
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var file = Path.Combine(folder, "space.db");
		using (var space = OnAnotherThread(() => OpenFile(file, false, false))) {
			var item = new Item { Name = "one", Value = 1 };
			space.AcceptNew(item);
			await Task.Delay(10).ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
			item.Value = 2;
			await Task.Delay(10).ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
			space.Commit();
		}

		// What the method did on either side of the waits is stored
		using var again = OpenFile(file, false, false);
		Assert.That(again.Get((Item item) => item.Name, "one").Value, Is.EqualTo(2));
	}

	/// <summary>Several threads save into one space at once. Their calls run one after the other and none is lost.</summary>
	[Test]
	public void ConcurrentSaves_AreAllStored() {
		// Eight threads store fifty objects each, and read the space meanwhile
		using var stream = new MemoryStream();
		using (var space = OpenMemory(stream)) {
			Parallel.For(0, 8, new ParallelOptions { MaxDegreeOfParallelism = 8 }, thread => {
				for (var number = 0; number < 50; number++) {
					space.Save(new Item { Name = $"item {thread}.{number}", Value = number });
					Assert.That(space.Get((Item item) => item.Name, $"item {thread}.{number}").Value, Is.EqualTo(number));
				}
			});
			Assert.That(space.Count<Item>(), Is.EqualTo(400));
		}

		// The storage holds each of them once
		using var again = OpenMemory(stream);
		Assert.That(again.GetAll<Item>().Select(item => item.Name).Distinct().Count(), Is.EqualTo(400));
	}

	/// <summary>
	/// The space and its dimensions have one lock. It is free between calls, and whoever works on a dimension's storage directly keeps the
	/// calls of other threads waiting.
	/// </summary>
	[Test]
	public void Dimension_SharesTheLockOfItsSpace() {
		// An open space holds no lock by itself
		using var stream = new MemoryStream();
		using var space = OpenMemory(stream);
		space.Save(new Item { Name = "one", Value = 1 });
		Assert.That(space.IsLocked, Is.False);

		// A call from another thread waits for a scope on the dimension
		Task<long> count;
		using (space.Dimensions[0].Container.ObjectStream.EnterAccessScope()) {
			Assert.That(space.IsLocked, Is.True);
			count = Task.Run(() => space.Count<Item>());
			Assert.That(count.Wait(TimeSpan.FromMilliseconds(200)), Is.False);
		}
		Assert.That(count.Wait(TimeSpan.FromSeconds(30)), Is.True);
		Assert.That(count.Result, Is.EqualTo(1));
	}

	// Opens a file space that finds changed objects by itself, with the attachments the test asks for.
	private static FileObjectSpace OpenFile(string file, bool collects, bool isMerkleized) {
		var builder = new ObjectSpaceBuilder()
			.UseFile(file)
			.AutoLoad()
			.AutoSave()
			.CompareAtFlush();
		if (collects)
			builder.WithGarbageCollection();
		builder
			.AddDimension<Item>(true)
				.AsRoot()
				.WithUniqueIndexOn(item => item.Name)
				.WithChangeTrackingVia(item => item.Dirty)
				.Done();

		// The trees are added to the dimensions that were declared
		if (isMerkleized)
			builder.Merkleized();
		return (FileObjectSpace)builder.Build();
	}

	// Opens a space over the caller's memory stream.
	private static ObjectSpace OpenMemory(MemoryStream stream) {
		var builder = new ObjectSpaceBuilder()
			.UseMemoryStream(stream)
			.AutoLoad();
		builder
			.AddDimension<Item>(true)
				.WithUniqueIndexOn(item => item.Name)
				.WithChangeTrackingVia(item => item.Dirty)
				.Done();
		return builder.Build();
	}

	// Makes a call on a thread of its own and gives what it returned or threw. A call that waits for a lock nobody gives back fails the test.
	private static T OnAnotherThread<T>(Func<T> call) {
		T result = default;
		ExceptionDispatchInfo failure = null;
		var thread = new Thread(() => {
			try {
				result = call();
			} catch (Exception error) {
				failure = ExceptionDispatchInfo.Capture(error);
			}
		}) { IsBackground = true };
		thread.Start();
		Assert.That(thread.Join(TimeSpan.FromSeconds(30)), Is.True, "The call did not return");
		failure?.Throw();
		return result;
	}

	// The same for a call that returns nothing.
	private static void OnAnotherThread(Action call)
		=> OnAnotherThread(() => {
			call();
			return true;
		});

	#region Inner Types

	/// <summary>An object of the space.</summary>
	public class Item {

		/// <summary>The unique name.</summary>
		public string Name { get; set; }

		/// <summary>A value to change.</summary>
		public int Value { get; set; }

		/// <summary>Whether the object has changed since it was stored.</summary>
		[Transient]
		public bool Dirty { get; set; }
	}

	#endregion
}
