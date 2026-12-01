// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>One hop of the route a <see cref="TracerouteDataSource"/> traces: the router, or the destination, that answered a request allowed to
/// travel that many hops.</summary>
/// <param name="Hop">How many hops the request was allowed to travel, from one.</param>
/// <param name="Address">The address that answered. Empty when nothing answered, which a router that still forwards traffic may do.</param>
/// <param name="HostName">The name of the address that answered. Empty when it has none or the lookup took too long.</param>
/// <param name="IsDestination">Whether the destination itself answered, which ends the route.</param>
/// <param name="RoundTripMilliseconds">How long the answer took. Null when nothing answered.</param>
public sealed record NetworkRouteHop(int Hop, string Address, string HostName, bool IsDestination, long? RoundTripMilliseconds) {
	/// <summary>Whether a router or the destination answered at this hop.</summary>
	public bool Answered => Address.Length > 0;
}
