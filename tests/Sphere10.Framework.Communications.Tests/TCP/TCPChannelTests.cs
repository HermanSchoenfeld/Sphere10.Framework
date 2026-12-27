// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>Tests what a <see cref="TCPChannel"/> send delivers over loopback, and what it reports when nothing listens.</summary>
[TestFixture]
public class TCPChannelTests {
	private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

	/// <summary>A send connects to the remote endpoint, delivers its bytes and closes the connection.</summary>
	[Test]
	public async Task SendDeliversItsBytesToTheRemoteEndpoint() {
		// A listener stands in for the remote end
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		try {
			await using var channel = new TCPChannel(new IPEndPoint(IPAddress.Loopback, 0), (IPEndPoint)listener.LocalEndpoint, CommunicationRole.Client);
			await channel.OpenAsync();
			var payload = Enumerable.Range(0, 5000).Select(index => (byte)index).ToArray();
			var accepted = listener.AcceptTcpClientAsync();
			var sent = await channel.TrySendBytesAsync(payload).WaitAsync(Wait);

			// The listener reads the whole payload, up to the end of the connection
			using var client = await accepted.WaitAsync(Wait);
			using var received = new MemoryStream();
			await client.GetStream().CopyToAsync(received).WaitAsync(Wait);
			Assert.That(sent, Is.True);
			Assert.That(received.ToArray(), Is.EqualTo(payload));
		} finally {
			listener.Stop();
		}
	}

	/// <summary>A send to an endpoint where nothing listens reports false.</summary>
	[Test]
	public async Task SendToAnEndpointThatRefusesReportsFalse() {
		// The port was free a moment ago and has no listener now
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		var unused = (IPEndPoint)listener.LocalEndpoint;
		listener.Stop();
		await using var channel = new TCPChannel(new IPEndPoint(IPAddress.Loopback, 0), unused, CommunicationRole.Client);
		await channel.OpenAsync();

		// The refused connection is a failed send, not an exception
		Assert.That(await channel.TrySendBytesAsync(new byte[] { 1, 2, 3 }).WaitAsync(Wait), Is.False);
	}
}
