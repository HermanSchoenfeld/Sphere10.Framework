// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

/// <summary>
/// A data source that runs one network probe step by step and serves its results as they arrive, as every
/// <see cref="SteppedDataSourceBase{TResult}"/> does. A step is one echo request, one hop of a route, one batch of ports or one server's answer.
/// </summary>
/// <remarks>A probe is one run. Its host and options are given at construction, and a new run is a new probe. Nothing is contacted until
/// <see cref="SteppedDataSourceBase{TResult}.StartAsync"/> or a refresh.</remarks>
/// <typeparam name="TResult">What one result of the probe is, such as one echo reply.</typeparam>
public abstract class NetworkProbeDataSourceBase<TResult> : SteppedDataSourceBase<TResult> {

	/// <summary>Creates a dormant probe.</summary>
	/// <param name="scheduler">The started scheduler that times the steps, or null for the process-wide asynchronous scheduler.</param>
	protected NetworkProbeDataSourceBase(Scheduler scheduler = null)
		: base(scheduler) {
	}

	/// <summary>Resolves a host name to the address a probe contacts, an IPv4 address when the name has one. An address written out is returned as it is.</summary>
	protected static async Task<IPAddress> ResolveHostAsync(string host, TimeSpan timeout, CancellationToken cancellationToken) {
		// An address needs no lookup.
		if (IPAddress.TryParse(host, out var literal))
			return literal;

		// A name that resolves to nothing cannot be probed.
		var resolved = await Tools.Network.ResolveHostAsync(host, timeout, cancellationToken).ConfigureAwait(false);
		var address = resolved.Addresses.OrderBy(candidate => candidate.AddressFamily == AddressFamily.InterNetwork ? 0 : 1).FirstOrDefault();
		Guard.Ensure(address != null, $"The name {host} has no addresses.");
		return address;
	}
}
