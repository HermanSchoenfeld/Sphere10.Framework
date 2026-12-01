// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Traces the route to a host. Each step sends one echo request that may travel one hop further than the last, and adds the router, or
/// the destination, that answered it. The route ends when the destination answers or <see cref="MaximumHops"/> were tried.
/// </summary>
/// <remarks>The host's name is resolved once, by the first step. Start the probe with <see cref="SteppedDataSourceBase{TResult}.StartAsync"/>.</remarks>
public class TracerouteDataSource : NetworkProbeDataSourceBase<NetworkRouteHop> {
	/// <summary>How long the lookup of an answering router's name may take before the hop is recorded without a name.</summary>
	public static readonly TimeSpan NameLookupTimeout = TimeSpan.FromSeconds(1.5);
	private const string NoAddress = "0.0.0.0";
	private IPAddress _address;
	private int _hop;
	private bool _reached;

	/// <summary>Creates a dormant trace of the route to a host.</summary>
	/// <param name="host">The name or the address to trace the route to.</param>
	/// <param name="maximumHops">The most hops to try, from 1 to 255.</param>
	/// <param name="timeout">How long each hop, and the lookup of the host's name, may take.</param>
	/// <param name="scheduler">The started scheduler that times the hops, or null for the process-wide asynchronous scheduler.</param>
	public TracerouteDataSource(string host, int maximumHops, TimeSpan timeout, Scheduler scheduler = null)
		: base(scheduler) {
		// The inputs of a run never change, so they are checked once.
		Guard.ArgumentNotNullOrWhitespace(host, nameof(host));
		Guard.ArgumentInRange(maximumHops, 1, 255, nameof(maximumHops));
		Guard.Argument(timeout > TimeSpan.Zero, nameof(timeout), "Specify a positive hop timeout.");
		Host = host.Trim();
		MaximumHops = maximumHops;
		Timeout = timeout;
	}

	/// <summary>The name or the address the route is traced to.</summary>
	public string Host { get; }

	/// <summary>The most hops the run tries.</summary>
	public int MaximumHops { get; }

	/// <summary>How long each hop may take.</summary>
	public TimeSpan Timeout { get; }

	/// <summary>Whether the destination has not answered yet and hops are left to try.</summary>
	protected override bool HasMoreSteps => !_reached && _hop < MaximumHops;

	/// <summary>Tries the next hop and returns the router, or the destination, that answered it.</summary>
	protected override async Task<NetworkRouteHop[]> RunStepAsync(CancellationToken cancellationToken) {
		// The host's name is resolved once, before the first hop.
		_address ??= await ResolveHostAsync(Host, Timeout, cancellationToken).ConfigureAwait(false);

		// A request that may travel only this many hops is answered by the router where it runs out.
		var hop = _hop + 1;
		var probe = await Tools.Network.PingAsync(_address, Timeout, hop, cancellationToken).ConfigureAwait(false);
		var answered = !string.IsNullOrEmpty(probe.Address) && probe.Address != NoAddress;
		var reached = probe.Status == nameof(IPStatus.Success);

		// A router's name is a convenience. One without a name, or a slow lookup, leaves the name empty.
		var name = string.Empty;
		if (answered) {
			var responder = probe.Address;
			var lookup = ReadHostNameAsync(responder, cancellationToken);
			await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => name = await lookup.ConfigureAwait(false)).ConfigureAwait(false);
			cancellationToken.ThrowIfCancellationRequested();
			if (name == responder)
				name = string.Empty;
		}

		// The hop counts once its outcome is known.
		_hop = hop;
		_reached = reached;
		var roundTrip = answered ? probe.RoundTripMilliseconds ?? (long)Math.Round(probe.ElapsedMilliseconds ?? 0) : (long?)null;
		return new[] { new NetworkRouteHop(hop, answered ? probe.Address : string.Empty, name ?? string.Empty, reached, roundTrip) };
	}

	// Asks DNS for the name of an address that answered.
	private static async Task<string> ReadHostNameAsync(string address, CancellationToken cancellationToken)
		=> (await Tools.Network.ResolveHostAsync(address, NameLookupTimeout, cancellationToken).ConfigureAwait(false)).HostName;
}
