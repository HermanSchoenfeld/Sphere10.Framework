// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// The parameters of a <see cref="KademliaNode"/>. The defaults are the Kademlia paper's values where it gives one, except that a node republishes
/// its own pairs an hour before they would expire.
/// </summary>
/// <remarks>The nodes of one network must share <see cref="NetworkID"/> and <see cref="BucketCapacity"/>, as a node refuses the messages of another
/// network and an answer that names more contacts than its own, and should share the intervals. Change a value with a <c>with</c> expression on
/// <see cref="Default"/>.</remarks>
public sealed record KademliaSettings {
	/// <summary>The largest value a STORE can carry, which keeps every message within one UDP datagram.</summary>
	public const int MaxDatagramValueLength = 60000;

	/// <summary>The default values.</summary>
	public static KademliaSettings Default { get; } = new();

	/// <summary>
	/// The network the node belongs to, which every message it sends names. The node leaves a request of another network unanswered and counts an
	/// answer of another network as a failure, so networks that share addresses or bootstrap nodes stay apart. Any value serves, as long as every node
	/// of the network uses it.
	/// </summary>
	public uint NetworkID { get; init; }

	/// <summary>The paper's k, which is the contacts a bucket holds, the nodes a lookup returns and the nodes a pair is stored at.</summary>
	public int BucketCapacity { get; init; } = 20;

	/// <summary>The paper's α, which is the requests a lookup round sends at once.</summary>
	public int LookupParallelism { get; init; } = 3;

	/// <summary>The paper's b. A full bucket whose range excludes the node's own ID still splits while its depth is not a multiple of b.</summary>
	public int DigitBits { get; init; } = 5;

	/// <summary>The consecutive failed requests after which a contact is stale, so the newest replacement takes its place.</summary>
	public int EvictionLimit { get; init; } = 5;

	/// <summary>How long a request waits for its response.</summary>
	public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(2);

	/// <summary>How long a bucket goes without a lookup in its range before a lookup of a random ID in that range refreshes it.</summary>
	public TimeSpan BucketRefreshInterval { get; init; } = TimeSpan.FromHours(1);

	/// <summary>How long a pair another node stored here waits before this node republishes it, unless a new STORE of the pair arrives first.</summary>
	public TimeSpan RepublishInterval { get; init; } = TimeSpan.FromHours(1);

	/// <summary>
	/// How often a node republishes the pairs it published, which renews their lifetime. The default is an hour short of the paper's 24 hours, so the
	/// renewal reaches the other nodes before their copies expire, and the interval with <see cref="MaintenanceInterval"/> must stay below
	/// <see cref="ValueLifetime"/>.
	/// </summary>
	public TimeSpan OriginatorRepublishInterval { get; init; } = TimeSpan.FromHours(23);

	/// <summary>
	/// The pairs a republication sends out at once, each with a lookup of its own. A higher value gets through many pairs sooner and puts more requests
	/// on the network at a time.
	/// </summary>
	public int RepublishParallelism { get; init; } = 10;

	/// <summary>How long the copies of a published pair live at other nodes unless its publisher republishes it.</summary>
	public TimeSpan ValueLifetime { get; init; } = TimeSpan.FromHours(24);

	/// <summary>How often the node removes expired pairs, closes idle channels and runs the refreshes and republishes that are due.</summary>
	public TimeSpan MaintenanceInterval { get; init; } = TimeSpan.FromMinutes(1);

	/// <summary>How long a peer's channel stays open without traffic, which must exceed <see cref="RequestTimeout"/>.</summary>
	public TimeSpan ChannelIdleTimeout { get; init; } = TimeSpan.FromMinutes(10);

	/// <summary>The largest value the node publishes or stores for others, at most <see cref="MaxDatagramValueLength"/>.</summary>
	public int MaxValueLength { get; init; } = 32 * 1024;

	/// <summary>
	/// The most peers the node keeps a channel for at once, at least <see cref="BucketCapacity"/>. Beyond them a datagram from a new peer is dropped and
	/// a request to a new peer fails.
	/// </summary>
	public int MaxPeers { get; init; } = 10000;

	/// <summary>
	/// The most peers at one IP address the node keeps a channel for at once, at most <see cref="MaxPeers"/>. Beyond them a datagram from another peer at
	/// that address is dropped and a request to one fails. A network whose nodes share a host, such as one on the loopback address, needs a higher value.
	/// </summary>
	public int MaxPeersPerAddress { get; init; } = 16;

	/// <summary>
	/// How long a token the node gives a requester proves the requester's endpoint. A token is accepted for between half this time and this time after it
	/// was given, which must exceed <see cref="RequestTimeout"/>.
	/// </summary>
	public TimeSpan TokenLifetime { get; init; } = TimeSpan.FromMinutes(10);

	/// <summary>The most pairs the node holds for other nodes in each of its replica and cache storages.</summary>
	public int MaxStoredPairs { get; init; } = 65536;

	/// <summary>The most value bytes the node holds for other nodes in each of its replica and cache storages.</summary>
	public long MaxStoredBytes { get; init; } = 64L * 1024 * 1024;

	/// <summary>The most pairs that one IP address may have stored in each of the node's replica and cache storages, at most <see cref="MaxStoredPairs"/>.</summary>
	public int MaxStoredPairsPerSource { get; init; } = 4096;

	/// <summary>
	/// The most value bytes that one IP address may have stored in each of the node's replica and cache storages, at most <see cref="MaxStoredBytes"/>.
	/// </summary>
	public long MaxStoredBytesPerSource { get; init; } = 4L * 1024 * 1024;

	/// <summary>Throws an <see cref="ArgumentException"/> for a value outside its range.</summary>
	public void Validate() {
		// Counts and sizes
		Guard.ArgumentInRange(BucketCapacity, 1, 256, nameof(BucketCapacity));
		Guard.ArgumentInRange(LookupParallelism, 1, BucketCapacity, nameof(LookupParallelism));
		Guard.ArgumentInRange(DigitBits, 1, KademliaID.BitLength, nameof(DigitBits));
		Guard.ArgumentInRange(EvictionLimit, 1, int.MaxValue, nameof(EvictionLimit));
		Guard.ArgumentInRange(RepublishParallelism, 1, int.MaxValue, nameof(RepublishParallelism));
		Guard.ArgumentInRange(MaxValueLength, 0, MaxDatagramValueLength, nameof(MaxValueLength));
		Guard.ArgumentInRange(MaxPeers, BucketCapacity, int.MaxValue, nameof(MaxPeers));
		Guard.ArgumentInRange(MaxPeersPerAddress, 1, MaxPeers, nameof(MaxPeersPerAddress));
		Guard.ArgumentInRange(MaxStoredPairs, 0, int.MaxValue, nameof(MaxStoredPairs));
		Guard.ArgumentInRange(MaxStoredBytes, 0, long.MaxValue, nameof(MaxStoredBytes));
		Guard.ArgumentInRange(MaxStoredPairsPerSource, 0, MaxStoredPairs, nameof(MaxStoredPairsPerSource));
		Guard.ArgumentInRange(MaxStoredBytesPerSource, 0, MaxStoredBytes, nameof(MaxStoredBytesPerSource));

		// Intervals, of which the value lifetime travels in whole seconds
		Guard.Argument(RequestTimeout > TimeSpan.Zero, nameof(RequestTimeout), "The request timeout must be positive");
		Guard.Argument(BucketRefreshInterval > TimeSpan.Zero, nameof(BucketRefreshInterval), "The bucket refresh interval must be positive");
		Guard.Argument(RepublishInterval > TimeSpan.Zero, nameof(RepublishInterval), "The republish interval must be positive");
		Guard.Argument(OriginatorRepublishInterval > TimeSpan.Zero, nameof(OriginatorRepublishInterval), "The originator republish interval must be positive");
		Guard.Argument(ValueLifetime >= TimeSpan.FromSeconds(1) && ValueLifetime.TotalSeconds <= uint.MaxValue, nameof(ValueLifetime),
			"The value lifetime must be from one second to 2^32 - 1 seconds");
		Guard.Argument(MaintenanceInterval > TimeSpan.Zero, nameof(MaintenanceInterval), "The maintenance interval must be positive");
		Guard.Argument(ChannelIdleTimeout > RequestTimeout, nameof(ChannelIdleTimeout), "A channel must stay open longer than a request waits");
		Guard.Argument(TokenLifetime > RequestTimeout, nameof(TokenLifetime), "A token must last longer than a request waits");

		// A node republishes its pairs at the first maintenance run after the interval, which must come before their copies elsewhere expire
		Guard.Argument(OriginatorRepublishInterval + MaintenanceInterval < ValueLifetime, nameof(OriginatorRepublishInterval),
			"The originator republish interval and the maintenance interval together must be shorter than the value lifetime");
	}
}
