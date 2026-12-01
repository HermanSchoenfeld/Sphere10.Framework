// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>The ping and route probes against this computer's loopback address, which answers without any network.</summary>
[TestFixture]
public class PingAndTracerouteDataSourceTests {
	[Test]
	public async Task APingSendsItsCountOfEchoRequestsOneForEachStep() {
		// Three requests a tenth of a second apart
		await using var ping = new PingDataSource("127.0.0.1", 3, TimeSpan.FromSeconds(5)) { RefreshInterval = TimeSpan.FromMilliseconds(100) };
		Assert.That(ping.RefreshInterval, Is.EqualTo(TimeSpan.FromMilliseconds(100)));
		await ping.StartAsync();
		Assert.That(ping.Results, Has.Length.EqualTo(1), "Starting sends the first request at once.");
		await ping.Finished.WaitAsync(TimeSpan.FromSeconds(30));

		// Every request was answered by the address that was asked, in order
		var replies = ping.Results;
		Assert.That(replies.Select(reply => reply.Sequence), Is.EqualTo(new[] { 1, 2, 3 }));
		Assert.That(replies.Select(reply => reply.Status), Is.All.EqualTo(nameof(IPStatus.Success)));
		Assert.That(replies.Select(reply => reply.Address), Is.All.EqualTo("127.0.0.1"));
		Assert.That(replies.Select(reply => reply.RoundTripMilliseconds), Is.All.Not.Null);
		Assert.That((await ping.ReadRangeAsync(null, 10, 0, null, SortDirection.None)).Items, Is.EqualTo(replies));
	}

	[Test]
	public void APingIsOneSecondApartUnlessChangedAndRefusesInputsItCannotSend() {
		using var ping = new PingDataSource("localhost", 1, TimeSpan.FromSeconds(1));
		Assert.That(ping.RefreshInterval, Is.EqualTo(PingDataSource.DefaultInterval));
		Assert.That(() => new PingDataSource(" ", 1, TimeSpan.FromSeconds(1)), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => new PingDataSource("localhost", 0, TimeSpan.FromSeconds(1)), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => new PingDataSource("localhost", 1, TimeSpan.Zero), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => new PingDataSource("localhost", 1, TimeSpan.FromSeconds(1), 65501), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => new PingDataSource("localhost", 1, TimeSpan.FromSeconds(1), timeToLive: 0), Throws.InstanceOf<ArgumentException>());
	}

	[Test]
	public async Task ARouteToThisComputerEndsAtItsFirstHop() {
		await using var route = new TracerouteDataSource("127.0.0.1", 30, TimeSpan.FromSeconds(5));
		await route.StartAsync();
		await route.Finished.WaitAsync(TimeSpan.FromSeconds(30));
		var hop = route.Results.Single();
		Assert.That((hop.Hop, hop.Address, hop.IsDestination, hop.Answered), Is.EqualTo((1, "127.0.0.1", true, true)));
		Assert.That(hop.RoundTripMilliseconds, Is.Not.Null);
		Assert.That(() => new TracerouteDataSource("127.0.0.1", 0, TimeSpan.FromSeconds(1)), Throws.InstanceOf<ArgumentException>());
	}

	[Test]
	public async Task ANameWithoutAddressesFailsTheProbeAtItsFirstStep() {
		// The .invalid top-level domain never resolves
		await using var ping = new PingDataSource("no-such-host.invalid", 2, TimeSpan.FromSeconds(5));
		await ping.StartAsync();
		Assert.That(async () => await ping.Finished.WaitAsync(TimeSpan.FromSeconds(30)), Throws.Exception);
		Assert.That(ping.Results, Is.Empty);
		Assert.That(ping.Enabled, Is.False);
	}
}
