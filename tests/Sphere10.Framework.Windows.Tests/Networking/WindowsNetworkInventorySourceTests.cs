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
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Windows.Networking;

namespace Sphere10.Framework.Windows.Tests;

/// <summary>The DNS cache, neighbour table and DNS lookup data sources, and the IP configuration the adapter inventory reads. Nothing here
/// sends anything beyond a lookup of localhost.</summary>
[TestFixture]
public class WindowsNetworkInventorySourceTests {
	[Test]
	[Category("Integration")]
	public async Task ADnsLookupSourceAnswersForEachTypeInTurnOnItsFirstLoad() {
		// Windows answers both address types of localhost without asking the network
		var lookup = Tools.Windows.Network.CreateDnsQueryDataSource("localhost", new[] { WindowsDnsRecordType.A, WindowsDnsRecordType.AAAA, WindowsDnsRecordType.A });
		Assert.That(lookup.RequiresLoad, Is.True, "Nothing is asked before the first load.");
		Assert.That(lookup.Types, Is.EqualTo(new[] { WindowsDnsRecordType.A, WindowsDnsRecordType.AAAA }), "A type asked for twice is asked once.");
		var records = await Tools.DataSources.ReadAllAsync(lookup);
		Assert.That(records.Select(record => record.Type), Is.Ordered.Ascending, "The records come in the order of the types (A is 1, AAAA is 28).");
		Assert.That(records.Select(record => record.Data), Does.Contain(IPAddress.Loopback.ToString()));
		Assert.That(lookup.Capabilities.HasFlag(DataSourceCapabilities.CanNotify), Is.True);
	}

	[Test]
	public void ADnsLookupSourceRefusesInputsItCannotAsk() {
		Assert.That(() => new WindowsDnsQueryDataSource(" ", new[] { WindowsDnsRecordType.A }), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => new WindowsDnsQueryDataSource("localhost", Array.Empty<WindowsDnsRecordType>()), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => new WindowsDnsQueryDataSource("localhost", new[] { WindowsDnsRecordType.A }, IPAddress.IPv6Loopback), Throws.InstanceOf<ArgumentException>());
	}

	[Test]
	[Category("Integration")]
	public async Task TheDnsCacheAndNeighbourSourcesReadTheirTablesOnTheirFirstLoad() {
		// Each table is read once, when the source is first loaded
		var cache = Tools.Windows.Network.CreateDnsCacheDataSource();
		var neighbors = Tools.Windows.Network.CreateNeighborDataSource();
		Assert.That((cache.RequiresLoad, neighbors.RequiresLoad), Is.EqualTo((true, true)));
		var entries = await Tools.DataSources.ReadAllAsync(cache);
		var rows = await Tools.DataSources.CaptureAsync<WindowsNetworkNeighbor>(() => Tools.Windows.Network.CreateNeighborDataSource());
		Assert.That(entries.Select(entry => entry.Name), Is.All.Not.Empty);
		Assert.That(rows.Select(row => row.Address.AddressFamily), Is.All.EqualTo(AddressFamily.InterNetwork).Or.EqualTo(AddressFamily.InterNetworkV6));
		Assert.That((cache.Capabilities & DataSourceCapabilities.ReadOnly, neighbors.Capabilities & DataSourceCapabilities.ReadOnly),
			Is.EqualTo((DataSourceCapabilities.ReadOnly, DataSourceCapabilities.ReadOnly)));
	}

	[Test]
	[Category("Integration")]
	public void TheAdapterInventoryReadsEachAdaptersIpConfiguration() {
		// The loopback adapter always has 127.0.0.1 with an eight-bit mask and no DHCP
		var interfaces = Tools.Windows.Network.GetInterfaces();
		var loopback = interfaces.Single(adapter => adapter.InterfaceType == NetworkInterfaceType.Loopback);
		var address = loopback.UnicastAddresses.Single(item => item.Address.Equals(IPAddress.Loopback));
		Assert.That(address.IPv4Mask, Is.EqualTo(IPAddress.Parse("255.0.0.0")));
		Assert.That(loopback.UnicastAddresses.Select(item => item.Address), Is.EqualTo(loopback.Addresses), "Every address appears in both lists, in the same order.");
		Assert.That(loopback.UnicastAddresses.Where(item => item.Address.AddressFamily == AddressFamily.InterNetworkV6).Select(item => item.IPv4Mask), Is.All.Null);
		Assert.That(loopback.IsDhcpEnabled, Is.False);
		Assert.That(loopback.IPv4InterfaceIndex, Is.Positive);
		Assert.That(loopback.AddressError, Is.Null);
	}
}
