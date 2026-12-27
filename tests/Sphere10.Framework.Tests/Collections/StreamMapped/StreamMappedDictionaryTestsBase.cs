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
using Sphere10.Framework.NUnit;

namespace Sphere10.Framework.Tests;

[Category("StorageIntegration")]
public abstract class StreamMappedDictionaryTestsBase : StreamPersistedCollectionTestsBase {
	private const int EstimatedTestObjectSize = 400 + 256;

	[Test]
	public void AddNothing([ClusteredStreamsStorageTypeValues] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy) {
		var rng = new Random(31337);
		using (CreateDictionary(EstimatedTestObjectSize * 1, storageType, policy, out var clusteredDictionary)) {
			Assert.That(clusteredDictionary.Count, Is.EqualTo(0));
		}
	}

	[Test]
	public void AddOne([ClusteredStreamsStorageTypeValues] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy, [Values("alpha", "Unicode??????", "")] string key) {
		var rng = new Random(31337);
		using (CreateDictionary(EstimatedTestObjectSize * 1, storageType, policy, out var clusteredDictionary)) {
			clusteredDictionary.Add(key, new TestObject(rng));
			Assert.That(clusteredDictionary.Count, Is.EqualTo(1));
		}
	}

	[Test]
	public void ReuseRecord([ClusteredStreamsStorageTypeValues] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy, [Values("alpha", "Unicode??????", "")] string key) {
		var rng = new Random(31337);
		using (CreateDictionary(EstimatedTestObjectSize * 1, storageType, policy, out var clusteredDictionary)) {
			clusteredDictionary.Add(key, new TestObject(rng));
			clusteredDictionary.Remove(key);
			clusteredDictionary.Add(key, new TestObject(rng));
			Assert.That(clusteredDictionary.Count, Is.EqualTo(1));
		}
	}

	[Test]
	public void ContainsKey([ClusteredStreamsStorageTypeValues] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy, [Values("alpha", "Unicode??????", "")] string key) {
		var rng = new Random(31337);
		using (CreateDictionary(EstimatedTestObjectSize * 1, storageType, policy, out var clusteredDictionary)) {
			clusteredDictionary.Add(key, new TestObject(rng));
			Assert.That(clusteredDictionary.ContainsKey(key), Is.True);
		}
	}

	[Test]
	public void DoesNotContainKeyAfterRemove([ClusteredStreamsStorageTypeValues] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy, [Values("alpha", "Unicode??????", "")] string key) {
		var rng = new Random(31337);
		using (CreateDictionary(EstimatedTestObjectSize * 1, storageType, policy, out var clusteredDictionary)) {
			clusteredDictionary.Add(key, new TestObject(rng));
			clusteredDictionary.Remove(key);
			Assert.That(clusteredDictionary.ContainsKey(key), Is.False);
		}
	}

	[Test]
	public void ContainsKeyValuePair([ClusteredStreamsStorageTypeValues] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy, [Values("alpha", "Unicode??????", "")] string key) {
		var rng = new Random(31337);
		using (CreateDictionary(EstimatedTestObjectSize * 1, storageType, policy, out var clusteredDictionary)) {
			var value = new TestObject(rng);
			var kvp = KeyValuePair.Create(key, value);
			clusteredDictionary.Add(kvp);
			Assert.That(clusteredDictionary.Contains(kvp), Is.True);
		}
	}

	[Test]
	public void DoesNotContainKeyValuePair_SameKeyDifferentValue([ClusteredStreamsStorageTypeValues] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy, [Values("alpha", "Unicode??????", "")] string key) {
		var rng = new Random(31337);
		using (CreateDictionary(EstimatedTestObjectSize * 1, storageType, policy, out var clusteredDictionary)) {
			var value = new TestObject(rng);
			var kvp = KeyValuePair.Create(key, value);
			clusteredDictionary.Add(kvp);
			value.A += "1";
			Assert.That(clusteredDictionary.Contains(kvp), Is.False);
		}
	}

	[Test]
	public void RemoveByKey([ClusteredStreamsStorageTypeValues] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy, [Values("alpha", "Unicode??????", "")] string key) {
		var rng = new Random(31337);
		using (CreateDictionary(EstimatedTestObjectSize * 1, storageType, policy, out var clusteredDictionary)) {
			clusteredDictionary.Add(key, new TestObject(rng));
			clusteredDictionary.Remove(key);
			Assert.That(clusteredDictionary.Count, Is.EqualTo(0));
		}
	}

	[Test]
	public void RemoveByKeyValuePair([ClusteredStreamsStorageTypeValues] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy, [Values("alpha", "Unicode??????", "")] string key) {
		var rng = new Random(31337);
		using (CreateDictionary(EstimatedTestObjectSize * 1, storageType,  policy, out var clusteredDictionary)) {
			clusteredDictionary.Add(key, new TestObject(rng));
			clusteredDictionary.Remove(key);
			Assert.That(clusteredDictionary.Count, Is.EqualTo(0));
		}
	}

	/// <summary>
	/// Makes the next <c>MoveNext</c> of a running enumeration of the entries, the keys or the values throw after any change of the dictionary, from the
	/// first entry and from the last.
	/// </summary>
	[Test]
	public void AChangeStopsARunningEnumeration(
		[Values("Entries", "Keys", "Values")] string view, [Values("Add", "AddIntoAFreedSlot", "Update", "Remove", "RemoveAt", "Clear")] string change,
		[Values] bool atLastEntry) {
		// The dictionary holds three entries, after a freed slot when the change is to fill one
		var rng = new Random(31337);
		using var cleanup = CreateDictionary(EstimatedTestObjectSize * 5, StorageType.MemoryStream, ClusteredStreamsPolicy.Default, out var dictionary);
		if (change == "AddIntoAFreedSlot")
			dictionary.Add("spare", new TestObject(rng));
		foreach (var key in new[] { "A", "B", "C" })
			dictionary.Add(key, new TestObject(rng));
		if (change == "AddIntoAFreedSlot")
			Assert.That(dictionary.Remove("spare"), Is.True);

		// The enumeration stands on the first or the last of them
		using var enumerator = (view switch {
			"Entries" => dictionary.Cast<object>(),
			"Keys" => dictionary.Keys,
			_ => dictionary.Values
		}).GetEnumerator();
		for (var moves = atLastEntry ? 3 : 1; moves > 0; moves--)
			Assert.That(enumerator.MoveNext(), Is.True);

		// Change the dictionary
		switch (change) {
			case "Add":
			case "AddIntoAFreedSlot":
				dictionary.Add("D", new TestObject(rng));
				break;
			case "Update":
				dictionary["A"] = new TestObject(rng);
				break;
			case "Remove":
				Assert.That(dictionary.Remove("A"), Is.True);
				break;
			case "RemoveAt":
				Assert.That(dictionary.TryFindKey("A", out var index), Is.True);
				dictionary.RemoveAt(index);
				break;
			default:
				dictionary.Clear();
				break;
		}

		Assert.That(() => enumerator.MoveNext(), Throws.InvalidOperationException.With.Message.Contains("changed during enumeration"));
	}

#if DEBUG
	[Test]
	public void IntegrationTests_Heavy([Values(StorageType.MemoryStream)] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy, [Values(250)] int maxItems) {
		var keyGens = 0;
		var completedIterations = 0;
		using (CreateDictionary(EstimatedTestObjectSize * maxItems, storageType, policy, out var clusteredDictionary)) {
			AssertEx.DictionaryIntegrationTest(
				clusteredDictionary,
				maxItems,
				(rng) => ($"{keyGens++}_{rng.NextString(0, 100)}", new TestObject(rng)),
				iterations: 250,
				valueComparer: new TestObjectEqualityComparer(),
				endOfIterTest: () => {
					completedIterations++;
					if (completedIterations % 25 == 0)
						TestContext.Progress.WriteLine($"{TestContext.CurrentContext.Test.FullName}: {completedIterations}/250 iterations completed.");
				}
			);
		}
	}
#endif

	[Test]
	public void IntegrationTests([ClusteredStreamsStorageTypeValues] StorageType storageType, [ClusteredStreamsPolicyTestValues] ClusteredStreamsPolicy policy, [Values(23)] int maxItems) {
		var keyGens = 0;
		using (CreateDictionary(maxItems * EstimatedTestObjectSize, storageType, policy, out var clusteredDictionary)) {
			AssertEx.DictionaryIntegrationTest(
				clusteredDictionary,
				maxItems,
				(rng) => ($"{keyGens++}_{rng.NextString(0, 100)}", new TestObject(rng)),
				iterations: 10,
				valueComparer: new TestObjectEqualityComparer()
			);
		}
	}

	protected IDisposable CreateDictionary(int estimatedMaxByteSize, StorageType storageType, ClusteredStreamsPolicy policy, out IStreamMappedDictionary<string, TestObject> clusteredDictionary) {
		var disposables = CreateDictionary(
			estimatedMaxByteSize,
			storageType,
			policy,
			new StringSerializer(Encoding.UTF8).AsReferenceSerializer(),
			new TestObjectSerializer(),
			EqualityComparer<string>.Default,
			new TestObjectEqualityComparer(),
			out clusteredDictionary
		);
		if (clusteredDictionary.RequiresLoad)
			clusteredDictionary.Load();
		return disposables;
	}

	protected abstract IDisposable CreateDictionary<TKey, TValue>(int estimatedMaxByteSize, StorageType storageType, ClusteredStreamsPolicy policy, IItemSerializer<TKey> keySerializer, IItemSerializer<TValue> valueSerializer,
	                                                              IEqualityComparer<TKey> keyComparer, IEqualityComparer<TValue> valueComparer, out IStreamMappedDictionary<TKey, TValue> clusteredDictionary);

}

