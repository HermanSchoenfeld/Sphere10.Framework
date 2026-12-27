// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: David Price
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

//TODO: needs rewrite, use stream extensions to build buffer

using System;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

public class TCPChannel : ProtocolChannel {

	public IPEndPoint LocalEndpoint { get; }
	public IPEndPoint RemoteEndpoint { get; }
	private TcpListener _tcpListener;

	public TCPChannel(IPEndPoint localEndpoint, IPEndPoint remoteEndpoint, CommunicationRole role) {
		LocalEndpoint = localEndpoint;
		RemoteEndpoint = remoteEndpoint;
		LocalRole = role;
		_tcpListener = new TcpListener(LocalEndpoint.Address, LocalEndpoint.Port);
	}

	public override CommunicationRole LocalRole { get; }

	protected override async Task OpenInternalAsync() {
		_tcpListener.Start();
		SystemLog.Info("TCPChannel Opened");
	}

	protected override async Task CloseInternalAsync() {
		_tcpListener?.Stop();
		SystemLog.Info("TCPChannel Closed");
	}

	public override bool IsConnectionAlive() {
		return _tcpListener != null;
	}

	protected override async Task<byte[]> ReceiveBytesInternalAsync(CancellationToken cancellationToken) {

//SystemLog.Info("TCPChannel About to Block Waiting for Connection");
		using (var client = await _tcpListener.AcceptTcpClientAsync().WithCancellationToken(cancellationToken)) {
//SystemLog.Info("TCPChannel Accepted Connection");
			using (var stream = client.GetStream()) {
				var buffer = new byte[1024];

				using (var memoryStream = new MemoryStream()) {
					while (stream.DataAvailable) {
						var size = await stream.ReadAsync(buffer, cancellationToken);
						memoryStream.Write(buffer, 0, size);
					}

					return memoryStream.ToArray();
				}
			}
		}
	}

	protected override async Task<bool> TrySendBytesInternalAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) {

		try {
//SystemLog.Info($"TCP Channel Sending to: {RemoteEndpoint.Address} Port: {RemoteEndpoint.Port}");

			using (var sender = new TcpClient(RemoteEndpoint.AddressFamily)) {
				await sender.ConnectAsync(RemoteEndpoint.Address, RemoteEndpoint.Port, cancellationToken);
				using (var stream = sender.GetStream()) {
					await stream.WriteAsync(bytes, cancellationToken);
					return true;
				}
			}
		} catch (Exception e) {

			SystemLog.Info($"ERROR Sending {e.Message}");

			return false;
		}
	}
}

