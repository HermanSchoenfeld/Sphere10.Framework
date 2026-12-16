// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class StreamMappedDictionaryCLKTests : StreamMappedDictionaryTestsBase {
	private const int DefaultClusterDataSize = 32;

	[Test]
	public void TestHeader() {
		var dict = StreamMappedFactory.CreateDictionaryClk<string, string>(
			new MemoryStream(),
			21,
			new StringSerializer().AsReferenceSerializer().AsConstantSize(11),
			new StringSerializer(),
			reservedStreamCount: 33,
			policy: ClusteredStreamsPolicy.Performance);
		if (dict.RequiresLoad)
			dict.Load();
		Assert.That(dict.ObjectStream.Streams.Header.ClusterSize, Is.EqualTo(21));
		Assert.That(dict.ObjectStream.Streams.Header.ReservedStreams, Is.EqualTo(33));
	}

	/// <summary>Verifies that the key tree takes the nodes that removals freed before the dictionary was closed, so the tree does not grow.</summary>
	[Test]
	public void KeyTreeUsesFreedNodesAfterAReopen() {
		// Most keys are removed and the dictionary is closed, which leaves the key tree with many more free nodes than used ones
		using var stream = new MemoryStream();
		long length;
		using (var dictionary = OpenNumbers(stream)) {
			for (var key = 0L; key < 2000; key++)
				dictionary.Add(key, -key);
			for (var key = 10L; key < 2000; key++)
				Assert.That(dictionary.Remove(key), Is.True);
			length = KeyTreeLength(dictionary);
		}

		// Half as many new keys need fewer nodes than were freed
		using var reopened = OpenNumbers(stream);
		for (var key = 2000L; key < 3000; key++)
			reopened.Add(key, -key);
		Assert.That(reopened.Count, Is.EqualTo(1010));
		Assert.That(reopened[2999], Is.EqualTo(-2999));
		Assert.That(KeyTreeLength(reopened), Is.EqualTo(length), "New nodes must come from the freed ones");
	}

	/// <summary>Verifies that storage with the three reserved streams of earlier versions, which have none for the free list, is refused.</summary>
	[Test]
	public void StorageWithoutAFreeListStreamIsRefused() {
		// The recyclable slots, the keys by position and the key tree took one stream each
		using var stream = new MemoryStream();
		new ClusteredStreams(stream, DefaultClusterDataSize, reservedStreams: 3, autoLoad: true).Dispose();
		Assert.That(() => OpenNumbers(stream), Throws.InvalidOperationException.With.Message.Contains("need 4 but header declares 3"));
	}

	protected override IDisposable CreateDictionary<TKey, TValue>(int estimatedMaxByteSize, StorageType storageType, ClusteredStreamsPolicy policy, IItemSerializer<TKey> keySerializer, IItemSerializer<TValue> valueSerializer,
	                                                              IEqualityComparer<TKey> keyComparer, IEqualityComparer<TValue> valueComparer, out IStreamMappedDictionary<TKey, TValue> clusteredDictionary) {
		var disposable = base.CreateStream(storageType, estimatedMaxByteSize, out var stream);
		clusteredDictionary = StreamMappedFactory.CreateDictionaryClk<TKey, TValue>(stream,
			DefaultClusterDataSize,
			keySerializer.AsConstantSize(256),
			valueSerializer,
			keyComparer,
			valueComparer,
			policy
		);
		Debug.Assert(clusteredDictionary is StreamMappedDictionaryCLK<TKey, TValue>, "Not correct implementation");
		if (clusteredDictionary.RequiresLoad)
			clusteredDictionary.Load();
		return new Disposables(clusteredDictionary, disposable);
	}

	// Creates a dictionary of numbers in an empty stream, or opens the one the stream already holds
	private static StreamMappedDictionaryCLK<long, long> OpenNumbers(Stream stream)
		=> StreamMappedFactory.CreateDictionaryClk(stream, DefaultClusterDataSize, PrimitiveSerializer<long>.Instance, PrimitiveSerializer<long>.Instance, autoLoad: true);

	// Returns the length of the stream that holds the nodes of a dictionary's key tree
	private static long KeyTreeLength(StreamMappedDictionaryCLK<long, long> dictionary) {
		// The tree is a child of the key store and is named after it
		var streams = dictionary.ObjectStream.Streams;
		using var access = streams.EnterAccessScope();
		var tree = (BTreeStorageAttachment<long, long>)streams.Attachments["Key Store [BTree]"];
		return streams.GetStreamDescriptor(tree.BaseReservedStreamIndex).Size;
	}

}

