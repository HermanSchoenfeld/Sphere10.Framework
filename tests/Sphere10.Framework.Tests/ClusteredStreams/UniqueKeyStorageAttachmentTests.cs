// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Runs the key store tests on <see cref="UniqueKeyStorageAttachment{TKey}"/>, which keeps its keys in a stored tree.</summary>
[TestFixture(BTreeType.BTree)]
[TestFixture(BTreeType.BTreePlus)]
[Parallelizable(ParallelScope.Children)]
public class UniqueKeyStorageAttachmentTests : UniqueKeyStorageAttachmentTestsBase<UniqueKeyStorageAttachment<long>> {
	private readonly BTreeType _type;

	public UniqueKeyStorageAttachmentTests(BTreeType type) => _type = type;

	protected override UniqueKeyStorageAttachment<long> CreateStore(ClusteredStreams streams)
		=> new(streams, "Keys", PrimitiveSerializer<long>.Instance, Comparer<long>.Default, new BTreeSpec(_type, 4));

	protected override void AddKey(UniqueKeyStorageAttachment<long> store, long slot, long key) => store.Add(slot, key);

	protected override void UpdateKey(UniqueKeyStorageAttachment<long> store, long slot, long key) => store.Update(slot, key);

	protected override void ReapKey(UniqueKeyStorageAttachment<long> store, long slot) => store.Reap(slot);
}
