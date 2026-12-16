// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>The port scan against listeners this fixture opens on the loopback address, and the WHOIS lookup against scripted servers.</summary>
[TestFixture]
public class PortScanAndWhoisDataSourceTests {
	[Test]
	public async Task APortScanListsTheOpenPortAndCountsTheOthers() {
		// One port that listens and one that was released, so nothing listens on it
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		using var stop = Tools.Scope.ExecuteOnDispose(listener.Stop);
		var open = ((IPEndPoint)listener.LocalEndpoint).Port;
		var released = new TcpListener(IPAddress.Loopback, 0);
		released.Start();
		var closed = ((IPEndPoint)released.LocalEndpoint).Port;
		released.Stop();

		// Windows refuses a connection to its own closed port after about two seconds, so each port is given ten
		await using var scan = new PortScanDataSource("127.0.0.1", new[] { closed, open, open }, TimeSpan.FromSeconds(10));
		Assert.That(scan.TotalPorts, Is.EqualTo(2), "A port named twice is tried once.");
		Assert.That(scan.Address, Is.Null);
		await scan.StartAsync();
		await scan.Finished.WaitAsync(TimeSpan.FromSeconds(60));
		Assert.That(scan.Address, Is.EqualTo(IPAddress.Loopback));
		Assert.That(scan.Results.Select(result => (result.Port, result.State)), Is.EqualTo(new[] { (open, NetworkPortState.Open) }));
		Assert.That((scan.ScannedPorts, scan.OpenPorts, scan.ClosedPorts + scan.UnansweredPorts), Is.EqualTo((2, 1, 1)));

		// Asked for, the port that is not open is a result as well, in port order
		await using var all = new PortScanDataSource("127.0.0.1", new[] { closed, open }, TimeSpan.FromSeconds(10), true);
		await all.StartAsync();
		await all.Finished.WaitAsync(TimeSpan.FromSeconds(60));
		Assert.That(all.Results.Select(result => result.Port), Is.EqualTo(new[] { closed, open }.OrderBy(port => port)));
	}

	[Test]
	public void APortScanRefusesPortsThatDoNotExist() {
		Assert.That(() => new PortScanDataSource("localhost", Array.Empty<int>(), TimeSpan.FromSeconds(1)), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => new PortScanDataSource("localhost", new[] { 0 }, TimeSpan.FromSeconds(1)), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => new PortScanDataSource("localhost", new[] { 65536 }, TimeSpan.FromSeconds(1)), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => new PortScanDataSource("localhost", new[] { 80 }, TimeSpan.Zero), Throws.InstanceOf<ArgumentException>());
	}

	[Test]
	public async Task AWhoisLookupFollowsEachAnswersReferralUntilAnAnswerRefersNowhereNew() {
		// The root refers to a registry, the registry to a registrar, and the registrar back to the registry
		var answers = new Dictionary<string, string> {
			["whois.root.example"] = "refer: whois.registry.example\n",
			["whois.registry.example"] = "Registrar WHOIS Server: whois.registrar.example\n",
			["whois.registrar.example"] = "Domain Name: EXAMPLE.COM\nwhois: WHOIS.REGISTRY.EXAMPLE\n"
		};
		await using var lookup = new ScriptedWhois("example.com", "whois.root.example", 4, answers);
		await lookup.StartAsync();
		Assert.That(lookup.Results.Select(answer => answer.Server), Is.EqualTo(new[] { "whois.root.example" }), "Each step asks one server.");
		await lookup.Finished.WaitAsync(TimeSpan.FromSeconds(30));
		Assert.That(lookup.Results.Select(answer => answer.Server), Is.EqualTo(new[] { "whois.root.example", "whois.registry.example", "whois.registrar.example" }));
		Assert.That(lookup.Asked, Is.EqualTo(3), "A server that was already asked is not asked again.");

		// A lookup that may ask one server asks the first only
		await using var single = new ScriptedWhois("example.com", "whois.root.example", 1, answers);
		await single.StartAsync();
		await single.Finished.WaitAsync(TimeSpan.FromSeconds(30));
		Assert.That(single.Results, Has.Length.EqualTo(1));
	}

	[Test]
	public void TheNextWhoisServerIsTheFirstThenEachReferralThatIsNewWithinTheLimit() {
		var root = new NetworkWhoisResult("whois.root.example", "example.com", "refer: whois.registry.example\n", false);
		var registry = new NetworkWhoisResult("whois.registry.example", "example.com", "whois: whois.root.example\n", false);
		var none = Array.Empty<NetworkWhoisResult>();
		Assert.That(Tools.Network.FindNextWhoisServer("whois.root.example", none, 4), Is.EqualTo("whois.root.example"));
		Assert.That(Tools.Network.FindNextWhoisServer(" ", none, 4), Is.Null);
		Assert.That(Tools.Network.FindNextWhoisServer("whois.root.example", new[] { root }, 4), Is.EqualTo("whois.registry.example"));
		Assert.That(Tools.Network.FindNextWhoisServer("whois.root.example", new[] { root }, 1), Is.Null, "The limit was reached.");
		Assert.That(Tools.Network.FindNextWhoisServer("whois.root.example", new[] { root, registry }, 4), Is.Null, "The referral names a server that was asked.");
	}

	#region Inner Types

	/// <summary>A WHOIS lookup whose servers answer from a table instead of the network.</summary>
	private sealed class ScriptedWhois : WhoisDataSource {
		private readonly Dictionary<string, string> _answers;
		private readonly Synchronized<int> _asked = new(0);

		public ScriptedWhois(string query, string firstServer, int maximumServers, Dictionary<string, string> answers)
			: base(query, firstServer, TimeSpan.FromSeconds(5), maximumServers) => _answers = answers;

		public int Asked => _asked.Value;

		protected override Task<NetworkWhoisResult> AskServerAsync(string server, CancellationToken cancellationToken) {
			// Every server asked is counted, so a test sees that none is asked twice.
			using (_asked.EnterWriteScope())
				_asked.Value++;
			return Task.FromResult(new NetworkWhoisResult(server, Query, _answers[server], false));
		}
	}

	#endregion
}
