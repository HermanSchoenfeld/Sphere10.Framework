// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Pings a host. Each step sends one echo request and adds what came of it, and the steps follow one another every
/// <see cref="PollingDataSource{TItem, TConcrete}.RefreshInterval"/>, one second unless changed, until <see cref="Count"/> requests were sent.
/// </summary>
/// <remarks>The host's name is resolved once, by the first step. Start the probe with <see cref="SteppedDataSourceBase{TResult}.StartAsync"/>.</remarks>
public class PingDataSource : NetworkProbeDataSourceBase<NetworkPingReply> {
	/// <summary>The interval between echo requests unless the refresh interval is changed.</summary>
	public static readonly TimeSpan DefaultInterval = TimeSpan.FromSeconds(1);
	private IPAddress _address;
	private int _sent;

	/// <summary>Creates a dormant ping of a host.</summary>
	/// <param name="host">The name or the address to ping.</param>
	/// <param name="count">How many echo requests the run sends.</param>
	/// <param name="timeout">How long each request, and the lookup of the host's name, may take.</param>
	/// <param name="packetSize">How many data bytes each request carries, from 0 to 65,500.</param>
	/// <param name="dontFragment">Whether a request too large for a link on the way is refused instead of split.</param>
	/// <param name="timeToLive">How many hops a request may travel, from 1 to 255.</param>
	/// <param name="scheduler">The started scheduler that times the requests, or null for the process-wide asynchronous scheduler.</param>
	public PingDataSource(string host, int count, TimeSpan timeout, int packetSize = 32, bool dontFragment = true, int timeToLive = 128, Scheduler scheduler = null)
		: base(scheduler) {
		// The inputs of a run never change, so they are checked once.
		Guard.ArgumentNotNullOrWhitespace(host, nameof(host));
		Guard.ArgumentGTE(count, 1, nameof(count));
		Guard.Argument(timeout > TimeSpan.Zero, nameof(timeout), "Specify a positive ping timeout.");
		Guard.ArgumentInRange(packetSize, 0, 65500, nameof(packetSize));
		Guard.ArgumentInRange(timeToLive, 1, 255, nameof(timeToLive));
		Host = host.Trim();
		Count = count;
		Timeout = timeout;
		PacketSize = packetSize;
		DontFragment = dontFragment;
		TimeToLive = timeToLive;
		RefreshInterval = DefaultInterval;
	}

	/// <summary>The name or the address that is pinged.</summary>
	public string Host { get; }

	/// <summary>How many echo requests the run sends.</summary>
	public int Count { get; }

	/// <summary>How long each request may take.</summary>
	public TimeSpan Timeout { get; }

	/// <summary>How many data bytes each request carries.</summary>
	public int PacketSize { get; }

	/// <summary>Whether a request too large for a link on the way is refused instead of split.</summary>
	public bool DontFragment { get; }

	/// <summary>How many hops a request may travel.</summary>
	public int TimeToLive { get; }

	/// <summary>Whether fewer requests were sent than the run asks for.</summary>
	protected override bool HasMoreSteps => _sent < Count;

	/// <summary>Sends one echo request and returns what came of it.</summary>
	protected override async Task<NetworkPingReply[]> RunStepAsync(CancellationToken cancellationToken) {
		// The host's name is resolved once, before the first request.
		_address ??= await ResolveHostAsync(Host, Timeout, cancellationToken).ConfigureAwait(false);

		// A request that was not answered is recorded under the address that was asked.
		var reply = await Tools.Network.PingAsync(_address, Timeout, TimeToLive, PacketSize, DontFragment, cancellationToken).ConfigureAwait(false);
		var address = string.IsNullOrEmpty(reply.Address) ? _address.ToString() : reply.Address;
		return new[] { new NetworkPingReply(++_sent, DateTime.UtcNow, address, reply.Status, reply.RoundTripMilliseconds) };
	}
}
