// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>Tests how <see cref="UDPServer"/> creates, routes and closes its per-endpoint channels.</summary>
[TestFixture]
public class UDPServerTests {

	/// <summary>Asking twice for an endpoint gives one open client channel.</summary>
	[Test]
	public async Task GetChannelReturnsOneClientChannelPerEndpoint() {
		// The second request finds the channel the first one created
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
		_ = server.Run();
		var created = new SynchronizedList<UDPServer.UDPServerChannel>();
		server.ChannelCreated += created.Add;
		var remote = new IPEndPoint(IPAddress.Loopback, 9);
		var first = await server.GetChannel(remote);
		var second = await server.GetChannel(remote);

		// One channel, opened in the client role
		Assert.That(second, Is.SameAs(first));
		Assert.That(first.LocalRole, Is.EqualTo(CommunicationRole.Client));
		Assert.That(first.State, Is.EqualTo(ProtocolChannelState.Open));
		Assert.That(created, Has.Count.EqualTo(1));
	}

	/// <summary>Every datagram from a sender reaches the one server channel created before its first datagram.</summary>
	[Test]
	public async Task DatagramsReachTheChannelOfTheirSender() {
		// The handler subscribes before the first datagram is delivered
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
		_ = server.Run();
		var received = new SynchronizedList<string>();
		var roles = new SynchronizedList<CommunicationRole>();
		server.ChannelCreated += channel => {
			// Each channel reports its role and the text it receives
			roles.Add(channel.LocalRole);
			channel.ReceivedBytes += bytes => received.Add(Encoding.UTF8.GetString(bytes.Span));
		};
		using var sender = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		await sender.SendAsync(Encoding.UTF8.GetBytes("one"), server.LocalEndpoint);
		await sender.SendAsync(Encoding.UTF8.GetBytes("two"), server.LocalEndpoint);

		// Both datagrams arrived on one server channel, and the server still runs
		Assert.That(() => received.Count, Is.EqualTo(2).After(5000, 10));
		Assert.That(received, Is.EquivalentTo(new[] { "one", "two" }));
		Assert.That(roles, Is.EqualTo(new[] { CommunicationRole.Server }));
		Assert.That(server.Channels.Count(), Is.EqualTo(1));
		Assert.That(server.Running, Is.True);
	}

	/// <summary>A closed channel is destroyed, and the sender's next datagram creates a new channel.</summary>
	[Test]
	public async Task ClosedChannelIsReplacedByTheNextDatagram() {
		// The first datagram creates a channel, which the test closes
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
		_ = server.Run();
		var created = new SynchronizedList<UDPServer.UDPServerChannel>();
		var destroyed = new SynchronizedList<UDPServer.UDPServerChannel>();
		server.ChannelCreated += created.Add;
		server.ChannelDestroyed += destroyed.Add;
		using var sender = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		await sender.SendAsync(new byte[] { 1 }, server.LocalEndpoint);
		Assert.That(() => created.Count, Is.EqualTo(1).After(5000, 10));
		await server.CloseChannel(created[0]);

		// The next datagram gets a new open channel
		await sender.SendAsync(new byte[] { 2 }, server.LocalEndpoint);
		Assert.That(() => created.Count, Is.EqualTo(2).After(5000, 10));
		Assert.That(destroyed, Is.EqualTo(new[] { created[0] }));
		Assert.That(created[0].State, Is.EqualTo(ProtocolChannelState.Closed));
		Assert.That(created[1], Is.Not.SameAs(created[0]));
		Assert.That(created[1].State, Is.EqualTo(ProtocolChannelState.Open));
	}

	/// <summary>At its channel limit the server drops datagrams from new endpoints and refuses new client channels, while known endpoints get through.</summary>
	[Test]
	public async Task ChannelLimitDropsNewEndpoints() {
		// A server with room for one channel gives it to the first sender, whose second datagram follows the other sender's
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0)) { MaxChannels = 1 };
		_ = server.Run();
		var received = new SynchronizedList<byte>();
		server.ChannelCreated += channel => channel.ReceivedBytes += bytes => received.Add(bytes.Span[0]);
		using var first = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		using var second = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		await first.SendAsync(new byte[] { 1 }, server.LocalEndpoint);
		await second.SendAsync(new byte[] { 2 }, server.LocalEndpoint);
		await first.SendAsync(new byte[] { 3 }, server.LocalEndpoint);

		// Only the first sender's datagrams arrived, on the one channel, and no client channel fits
		Assert.That(() => received.Count, Is.EqualTo(2).After(5000, 10));
		Assert.That(received, Is.EquivalentTo(new byte[] { 1, 3 }));
		Assert.That(server.Channels.Count(), Is.EqualTo(1));
		Assert.That(async () => await server.GetChannel(new IPEndPoint(IPAddress.Loopback, 9)), Throws.TypeOf<ProtocolException>());
	}

	/// <summary>Stopping the server destroys every channel before its run ends.</summary>
	[Test]
	public async Task StopDestroysEveryChannel() {
		// Two client channels exist when the server stops
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
		var run = server.Run();
		var destroyed = new SynchronizedList<UDPServer.UDPServerChannel>();
		server.ChannelDestroyed += destroyed.Add;
		var first = await server.GetChannel(new IPEndPoint(IPAddress.Loopback, 9));
		var second = await server.GetChannel(new IPEndPoint(IPAddress.Loopback, 10));
		server.Stop();
		await run;

		// Both were destroyed and closed
		Assert.That(destroyed, Is.EquivalentTo(new[] { first, second }));
		Assert.That(first.State, Is.EqualTo(ProtocolChannelState.Closed));
		Assert.That(server.Channels, Is.Empty);
		Assert.That(server.Running, Is.False);
	}
}
