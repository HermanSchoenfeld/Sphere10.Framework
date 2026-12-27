// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using static Sphere10.Framework.Tests.BSOBTestData;

namespace Sphere10.Framework.Tests;

/// <summary>Stores, purges by trait and reopens a <see cref="BSOBDictionary{TTrait}"/> whose values carry the time they were written.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class BSOBDictionaryTraitTests {
	private static readonly DateTime Monday = new(2026, 12, 21, 0, 0, 0, DateTimeKind.Utc);

	/// <summary>Reads back each value with its trait once the file is opened again, through the default serializer of the trait.</summary>
	[Test]
	public void TraitsAndValuesSurviveReopen() {
		// Commit two dated values, one of them empty
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary<DateTime>(fileDescriptor)) {
			dictionary.Add(Key(1), (Monday, Value(1, 3)));
			dictionary.Add(Key(2), (Monday.AddHours(5), []));
			dictionary.Commit();
		}

		// The reopened dictionary reads each trait and value
		using (var dictionary = new BSOBDictionary<DateTime>(fileDescriptor)) {
			AssertValue(dictionary, Key(1), Monday, Value(1, 3));
			AssertValue(dictionary, Key(2), Monday.AddHours(5), []);
			Assert.That(dictionary.Contains(new KeyValuePair<byte[], (DateTime, byte[])>(Key(1), (Monday, Value(1, 3)))), Is.True);
			Assert.That(dictionary.Contains(new KeyValuePair<byte[], (DateTime, byte[])>(Key(1), (Monday.AddDays(1), Value(1, 3)))), Is.False);
		}
	}

	/// <summary>
	/// Purges the keys whose latest value is dated before a given time, keeping a key dated again after it and a key dated at it, and keeps the rest through a
	/// reopen.
	/// </summary>
	[Test]
	public void PurgeBeforeDropsTheKeysOfEarlierTraits([Values(1, 2)] int pageSize) {
		// Date five keys a day apart, then date the first again after the cut
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary<DateTime>(fileDescriptor, pageSize: pageSize)) {
			for (var i = 0; i < 5; i++)
				dictionary.Add(Key(i), (Monday.AddDays(i), Value(i, 4)));
			dictionary[Key(0)] = (Monday.AddDays(10), Value(100, 2));
			dictionary.Purge(Monday.AddDays(3));
			AssertPurged(dictionary);
		}

		// The reopened dictionary holds the same keys
		using (var dictionary = new BSOBDictionary<DateTime>(fileDescriptor, pageSize: pageSize))
			AssertPurged(dictionary);

		// Keys dated before the cut are gone, and the first key keeps its later date
		static void AssertPurged(BSOBDictionary<DateTime> dictionary) {
			Assert.That(dictionary.Keys, Is.EquivalentTo(new[] { Key(0), Key(3), Key(4) }));
			AssertValue(dictionary, Key(0), Monday.AddDays(10), Value(100, 2));
			AssertValue(dictionary, Key(3), Monday.AddDays(3), Value(3, 4));
		}
	}

	/// <summary>Commits a purge that keeps no key, whose file holds no records afterwards, so the purged keys stay gone once the file is opened again.</summary>
	[Test]
	public void PurgeThatKeepsNothingSurvivesReopen([Values(1, 2)] int pageSize) {
		// Every key is dated before the cut
		using var tempFile = CreateTempFile(out var fileDescriptor);
		using (var dictionary = new BSOBDictionary<DateTime>(fileDescriptor, pageSize: pageSize)) {
			for (var i = 0; i < 3; i++)
				dictionary.Add(Key(i), (Monday.AddDays(i), Value(i, 4)));
			dictionary.Commit();
			dictionary.Purge(Monday.AddDays(10));
			Assert.That(dictionary.Count, Is.Zero);
		}

		// The reopened dictionary is empty
		using (var dictionary = new BSOBDictionary<DateTime>(fileDescriptor, pageSize: pageSize))
			Assert.That(dictionary.Count, Is.Zero);
	}

	/// <summary>Refuses a trait serializer whose size is not constant, since a trait is read from the front of a stored value, and closes the file it opened.</summary>
	[Test]
	public void TraitSerializerOfVariableSizeIsRefused() {
		// A string has no constant size
		using var tempFile = CreateTempFile(out var fileDescriptor);
		Assert.That(() => new BSOBDictionary<string>(fileDescriptor, new StringSerializer()), Throws.ArgumentException);

		// The refused dictionary left the file closed, so another one opens it
		using var dictionary = new BSOBDictionary<DateTime>(fileDescriptor);
		Assert.That(dictionary.Count, Is.Zero);
	}

	/// <summary>
	/// Sets a key's value atomically, so a key that another thread adds while the set prepares its value is replaced rather than added a second time.
	/// </summary>
	[Test]
	public void SetReplacesAKeyThatAnotherThreadAddsMeanwhile() {
		// A set serializes its trait before it enters the dictionary, and the serializer lets another thread add the same key meanwhile
		using var tempFile = CreateTempFile(out var fileDescriptor);
		var traitSerializer = new InterruptingTraitSerializer();
		using var dictionary = new BSOBDictionary<int>(fileDescriptor, traitSerializer);
		traitSerializer.Interruption = () => Task.Run(() => dictionary.Add(Key(1), (1, Value(1, 1)))).Wait();

		// The set replaces the value that the other thread added
		dictionary[Key(1)] = (InterruptingTraitSerializer.InterruptingTrait, Value(2, 2));
		Assert.That(dictionary.Count, Is.EqualTo(1));
		var (trait, value) = dictionary[Key(1)];
		Assert.That(trait, Is.EqualTo(InterruptingTraitSerializer.InterruptingTrait));
		Assert.That(value, Is.EqualTo(Value(2, 2)));
	}

	// Asserts the trait and value a key reads back
	private static void AssertValue(BSOBDictionary<DateTime> dictionary, byte[] key, DateTime trait, byte[] value) {
		// The trait and the value are compared apart, since a tuple compares arrays by reference
		var (actualTrait, actualValue) = dictionary[key];
		Assert.That(actualTrait, Is.EqualTo(trait));
		Assert.That(actualValue, Is.EqualTo(value));
	}

	#region Inner Types

	/// <summary>Serializes integer traits, running an interruption once when it serializes <see cref="InterruptingTrait"/>.</summary>
	private sealed class InterruptingTraitSerializer : PrimitiveSerializer<int> {
		public const int InterruptingTrait = 2;

		/// <summary>What runs the first time <see cref="InterruptingTrait"/> is serialized.</summary>
		public Action Interruption { get; set; }

		/// <summary>Runs the interruption the first time the trait is <see cref="InterruptingTrait"/>, then writes the trait.</summary>
		public override void Serialize(int item, EndianBinaryWriter writer, SerializationContext context) {
			// The interruption runs once, so a trait serialized again writes as usual
			if (item == InterruptingTrait && Interruption is { } interruption) {
				Interruption = null;
				interruption();
			}
			base.Serialize(item, writer, context);
		}
	}

	#endregion

}
