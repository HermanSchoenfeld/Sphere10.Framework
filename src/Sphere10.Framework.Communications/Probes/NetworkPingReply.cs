// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications;

/// <summary>What came of one echo request of a <see cref="PingDataSource"/>.</summary>
/// <param name="Sequence">The number of the request within its run, from one.</param>
/// <param name="TimestampUtc">When the outcome was recorded, in UTC.</param>
/// <param name="Address">The address that answered, or the address that was asked when nothing answered.</param>
/// <param name="Status">The outcome as the name of its <see cref="System.Net.NetworkInformation.IPStatus"/> value, such as Success or TimedOut.</param>
/// <param name="RoundTripMilliseconds">How long the answer took. Null when the request was not answered with an echo reply.</param>
public sealed record NetworkPingReply(int Sequence, DateTime TimestampUtc, string Address, string Status, long? RoundTripMilliseconds);
