// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>Tests that <see cref="KademliaNodeBuilder"/> gives a node the parts it was given and a default for every other part.</summary>
[TestFixture]
public class KademliaNodeBuilderTests {

	/// <summary>A node built from an endpoint alone has a random identifier, the default settings and its own storages in memory, and is not started.</summary>
	[Test]
	public async Task BuilderGivesEveryPartItsDefault() {
		// One builder builds two nodes
		var builder = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0));
		await using var first = builder.Build();
		await using var second = builder.Build();

		// Each node has its own identifier and storages
		Assert.That(first.Running, Is.False);
		Assert.That(first.Settings, Is.EqualTo(KademliaSettings.Default));
		Assert.That(first.ID, Is.Not.EqualTo(second.ID));
		Assert.That(new[] { first.OriginatorStorage, first.ReplicaStorage, first.CacheStorage, second.OriginatorStorage, second.ReplicaStorage, second.CacheStorage },
			Is.Unique.And.All.InstanceOf<KademliaMemoryStorage>());

		// A node built this way starts and publishes
		first.Start();
		Assert.That(first.Running, Is.True);
		Assert.That(await first.StoreAsync(KademliaID.Random(), [1]), Is.Empty);
	}

	/// <summary>A node uses the identifier, settings, storages, validator and clock its builder was given.</summary>
	[Test]
	public async Task BuilderUsesThePartsItIsGiven() {
		// Every part is given
		var id = KademliaID.Random();
		var settings = KademliaSettings.Default with { RequestTimeout = TimeSpan.FromMilliseconds(500), NetworkID = 5 };
		var (originators, replicas, cache) = (new KademliaMemoryStorage(), new KademliaMemoryStorage(), new KademliaMemoryStorage());
		var validator = new KademliaContentAddressValidator();
		var clock = new ManualTimeProvider();
		await using var node = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0))
			.WithID(id)
			.WithSettings(settings)
			.WithOriginatorStorage(originators)
			.WithReplicaStorage(replicas)
			.WithCacheStorage(cache)
			.WithValueValidator(validator)
			.WithLogger(new NoOpLogger())
			.WithTimeProvider(clock)
			.Build();
		Assert.That(node.ID, Is.EqualTo(id));
		Assert.That(node.Settings, Is.EqualTo(settings));
		Assert.That(node.OriginatorStorage, Is.SameAs(originators));
		Assert.That(node.ReplicaStorage, Is.SameAs(replicas));
		Assert.That(node.CacheStorage, Is.SameAs(cache));

		// A pair the node publishes enters the given storage at the clock's time
		node.Start();
		var key = KademliaID.Random();
		await node.StoreAsync(key, [1]);
		Assert.That(originators.TryGet(key, out var published), Is.True);
		Assert.That(published.StoredOn, Is.EqualTo(clock.GetUtcNow().UtcDateTime));

		// A raw peer's STORE meets the given validator and the given replica storage, under the settings' network
		using var peer = new KademliaRawPeer(node.Protocol);
		byte[] value = [1, 2, 3];
		Assert.That(await peer.StoreAsync(node.LocalEndpoint, KademliaID.Random(), value, false, TimeSpan.FromSeconds(5), settings.NetworkID), Is.False);
		Assert.That(await peer.StoreAsync(node.LocalEndpoint, KademliaID.FromKey(value), value, false, TimeSpan.FromSeconds(5), settings.NetworkID), Is.True);
		Assert.That(validator.Stores.Count, Is.EqualTo(2));
		Assert.That(replicas.Count, Is.EqualTo(1));
	}

	/// <summary>A builder refuses a missing part and settings out of range where they are given.</summary>
	[Test]
	public void BuilderRefusesWhatItCannotUse() {
		// Every part but the identifier is a reference that must be given
		var builder = new KademliaNodeBuilder(new IPEndPoint(IPAddress.Loopback, 0));
		Assert.That(() => new KademliaNodeBuilder(null), Throws.ArgumentNullException);
		Assert.That(() => builder.WithSettings(null), Throws.ArgumentNullException);
		Assert.That(() => builder.WithOriginatorStorage(null), Throws.ArgumentNullException);
		Assert.That(() => builder.WithReplicaStorage(null), Throws.ArgumentNullException);
		Assert.That(() => builder.WithCacheStorage(null), Throws.ArgumentNullException);
		Assert.That(() => builder.WithValueValidator(null), Throws.ArgumentNullException);
		Assert.That(() => builder.WithLogger(null), Throws.ArgumentNullException);
		Assert.That(() => builder.WithTimeProvider(null), Throws.ArgumentNullException);

		// Settings are validated when they are given, before a node is built from them
		Assert.That(() => builder.WithSettings(KademliaSettings.Default with { BucketCapacity = 0 }), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => builder.WithSettings(KademliaSettings.Default with { RepublishParallelism = 0 }), Throws.InstanceOf<ArgumentException>());
	}
}
