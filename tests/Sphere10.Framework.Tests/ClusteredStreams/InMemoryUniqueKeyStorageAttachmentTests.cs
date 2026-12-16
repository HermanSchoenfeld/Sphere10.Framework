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

/// <summary>Runs the key store tests on <see cref="InMemoryUniqueKeyStorageAttachment{TKey}"/>, which builds its dictionary from the stored keys when it opens.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class InMemoryUniqueKeyStorageAttachmentTests : UniqueKeyStorageAttachmentTestsBase<InMemoryUniqueKeyStorageAttachment<long>> {

	protected override InMemoryUniqueKeyStorageAttachment<long> CreateStore(ClusteredStreams streams)
		=> new(streams, "Keys", PrimitiveSerializer<long>.Instance, EqualityComparer<long>.Default);

	protected override void AddKey(InMemoryUniqueKeyStorageAttachment<long> store, long slot, long key) => store.Add(slot, key);

	protected override void UpdateKey(InMemoryUniqueKeyStorageAttachment<long> store, long slot, long key) => store.Update(slot, key);

	protected override void ReapKey(InMemoryUniqueKeyStorageAttachment<long> store, long slot) => store.Reap(slot);
}
