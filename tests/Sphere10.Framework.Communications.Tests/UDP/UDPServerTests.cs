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
using System.Text;
using System.Threading;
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
		_ = server.RunAsync();
		var created = new SynchronizedList<UDPServer.UDPServerChannel>();
		server.ChannelCreated += created.Add;
		var remote = new IPEndPoint(IPAddress.Loopback, 9);
		var first = await server.GetChannelAsync(remote);
		var second = await server.GetChannelAsync(remote);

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
		_ = server.RunAsync();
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
		_ = server.RunAsync();
		var created = new SynchronizedList<UDPServer.UDPServerChannel>();
		var destroyed = new SynchronizedList<UDPServer.UDPServerChannel>();
		server.ChannelCreated += created.Add;
		server.ChannelDestroyed += destroyed.Add;
		using var sender = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		await sender.SendAsync(new byte[] { 1 }, server.LocalEndpoint);
		Assert.That(() => created.Count, Is.EqualTo(1).After(5000, 10));
		await server.CloseChannelAsync(created[0]);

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
		_ = server.RunAsync();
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
		Assert.That(async () => await server.GetChannelAsync(new IPEndPoint(IPAddress.Loopback, 9)), Throws.TypeOf<ProtocolException>());
	}

	/// <summary>At its limit for one address the server drops datagrams from that address's new endpoints and refuses client channels to them.</summary>
	[Test]
	public async Task ChannelLimitPerAddressDropsNewEndpointsOfThatAddress() {
		// A server with room for one channel per address gives the loopback address's place to the first sender
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0)) { MaxChannelsPerAddress = 1 };
		_ = server.RunAsync();
		var received = new SynchronizedList<byte>();
		server.ChannelCreated += channel => channel.ReceivedBytes += bytes => received.Add(bytes.Span[0]);
		using var first = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		using var second = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		await first.SendAsync(new byte[] { 1 }, server.LocalEndpoint);
		await second.SendAsync(new byte[] { 2 }, server.LocalEndpoint);
		await first.SendAsync(new byte[] { 3 }, server.LocalEndpoint);

		// Only the first sender got through, no other loopback endpoint gets a channel, and another address still does
		Assert.That(() => received.Count, Is.EqualTo(2).After(5000, 10));
		Assert.That(received, Is.EquivalentTo(new byte[] { 1, 3 }));
		Assert.That(server.Channels.Count(), Is.EqualTo(1));
		Assert.That(async () => await server.GetChannelAsync(new IPEndPoint(IPAddress.Loopback, 9)), Throws.TypeOf<ProtocolException>());
		Assert.That((await server.GetChannelAsync(new IPEndPoint(IPAddress.Parse("192.0.2.1"), 9))).State, Is.EqualTo(ProtocolChannelState.Open));
	}

	/// <summary>A channel closed by its own Close, as an orchestrator's Finish does, is forgotten and destroyed, so its endpoint gets a new channel.</summary>
	[Test]
	public async Task ChannelClosedDirectlyIsForgottenAndReplaced() {
		// A client channel is closed without the server's CloseChannelAsync
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0)) { MaxChannelsPerAddress = 1 };
		_ = server.RunAsync();
		var destroyed = new SynchronizedList<UDPServer.UDPServerChannel>();
		server.ChannelDestroyed += destroyed.Add;
		var remote = new IPEndPoint(IPAddress.Loopback, 9);
		var first = await server.GetChannelAsync(remote);
		await first.CloseAsync();

		// The server destroyed it once, freed its address's place and opens a new channel for the endpoint
		Assert.That(destroyed, Is.EqualTo(new[] { first }));
		Assert.That(server.Channels, Is.Empty);
		var second = await server.GetChannelAsync(remote);
		Assert.That(second, Is.Not.SameAs(first));
		Assert.That(second.State, Is.EqualTo(ProtocolChannelState.Open));
		await server.CloseChannelAsync(first);
		Assert.That(destroyed, Has.Count.EqualTo(1));
	}

	/// <summary>A <see cref="UDPServer.ChannelDestroyed"/> handler that throws still lets the channel raise its own Closed event.</summary>
	[Test]
	public async Task AChannelDestroyedHandlerThatThrowsStillLetsTheChannelReportItsClose() {
		// The server's handler fails while the channel closes
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
		_ = server.RunAsync();
		server.ChannelDestroyed += _ => throw new InvalidOperationException("The handler failed.");
		var channel = await server.GetChannelAsync(new IPEndPoint(IPAddress.Loopback, 9));
		var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		channel.Closed += () => closed.TrySetResult();

		// The closer is told of the failure, and the channel still reports that it closed
		Assert.That(async () => await channel.CloseAsync(), Throws.InvalidOperationException);
		await closed.Task.WaitAsync(TimeSpan.FromSeconds(5));
		Assert.That(channel.State, Is.EqualTo(ProtocolChannelState.Closed));
	}

	/// <summary>A channel is in use while its handlers take a datagram, and a datagram for a retired channel goes to a new channel instead.</summary>
	[Test]
	public async Task DatagramForARetiredChannelOpensANewChannel() {
		// Each channel records what it receives, and the first datagram's handler waits until the test lets it return
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
		_ = server.RunAsync();
		var created = new SynchronizedList<UDPServer.UDPServerChannel>();
		var destroyed = new SynchronizedList<UDPServer.UDPServerChannel>();
		var received = new SynchronizedList<(UDPServer.UDPServerChannel Channel, byte Datagram)>();
		var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		server.ChannelCreated += channel => {
			created.Add(channel);
			channel.ReceivedBytes += bytes => {
				received.Add((channel, bytes.Span[0]));
				if (bytes.Span[0] == 1)
					release.Task.Wait();
			};
		};
		server.ChannelDestroyed += destroyed.Add;
		using var sender = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		await sender.SendAsync(new byte[] { 1 }, server.LocalEndpoint);
		Assert.That(() => received.Count, Is.EqualTo(1).After(5000, 10));

		// The channel cannot be retired while the handler has the datagram, and can once the handler has returned
		Assert.That(created[0].TryRetire(), Is.False);
		release.SetResult();
		Assert.That(() => created[0].InUse, Is.False.After(5000, 10));
		Assert.That(created[0].TryRetire(), Is.True);
		Assert.That(server.Channels, Is.EqualTo(new[] { created[0] }));

		// The next datagram finds the retired channel, which the server closes, and reaches a new one
		await sender.SendAsync(new byte[] { 2 }, server.LocalEndpoint);
		Assert.That(() => received.Count, Is.EqualTo(2).After(5000, 10));
		Assert.That(created, Has.Count.EqualTo(2));
		Assert.That(received[1], Is.EqualTo((created[1], (byte)2)));
		Assert.That(destroyed, Is.EqualTo(new[] { created[0] }));
		Assert.That(created[0].State, Is.EqualTo(ProtocolChannelState.Closed));
		Assert.That(server.Channels, Is.EqualTo(new[] { created[1] }));
	}

	/// <summary>Stopping the server destroys every channel before its run ends.</summary>
	[Test]
	public async Task StopDestroysEveryChannel() {
		// Two client channels exist when the server stops
		await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
		var run = server.RunAsync();
		var destroyed = new SynchronizedList<UDPServer.UDPServerChannel>();
		server.ChannelDestroyed += destroyed.Add;
		var first = await server.GetChannelAsync(new IPEndPoint(IPAddress.Loopback, 9));
		var second = await server.GetChannelAsync(new IPEndPoint(IPAddress.Loopback, 10));
		server.Stop();
		await run;

		// Both were destroyed and closed
		Assert.That(destroyed, Is.EquivalentTo(new[] { first, second }));
		Assert.That(first.State, Is.EqualTo(ProtocolChannelState.Closed));
		Assert.That(server.Channels, Is.Empty);
		Assert.That(server.Running, Is.False);
	}

	/// <summary>
	/// A stop that reaches the socket while a receive is starting ends the run without a fault. The system then reports the cancelled receive as an
	/// aborted operation instead of a cancellation.
	/// </summary>
	[Test]
	public async Task StopWhileAReceiveStartsEndsTheRunWithoutAFault() {
		// Many servers are stopped a varying moment after they start, on several threads at once, so that some stops meet the start of a receive
		var faults = new SynchronizedList<Exception>();
		await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => Task.Run(async () => {
			var spinner = new SpinWait();
			for (var i = 0; i < 1500; i++) {
				await using var server = new UDPServer(new IPEndPoint(IPAddress.Loopback, 0));
				var run = server.RunAsync();
				for (var spin = 0; spin < i % 40; spin++)
					spinner.SpinOnce(-1);
				server.Stop();
				var fault = await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => run);
				if (fault is not null)
					faults.Add(fault);
			}
		})));

		// Every run ended as a stop
		Assert.That(faults.Select(fault => fault.Message).Distinct(), Is.Empty, $"{faults.Count} of 48,000 runs failed");
	}
}
