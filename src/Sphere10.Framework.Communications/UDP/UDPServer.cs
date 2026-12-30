// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Serves many peers from one UDP socket, giving every remote endpoint its own <see cref="UDPServerChannel"/> that sends through that socket.
/// </summary>
/// <remarks>
/// <para><see cref="RunAsync"/> binds the socket before it returns its task, so <see cref="LocalEndpoint"/> then names the bound port, including one the
/// system chose for port 0, and a bind failure is thrown to the caller. The loop routes each datagram to its endpoint's channel until <see cref="Stop"/>
/// or disposal ends it, then closes every channel.</para>
/// <para>A channel is created when an accepted endpoint sends its first datagram, with the local role <see cref="CommunicationRole.Server"/>, or when
/// <see cref="GetChannelAsync"/> asks for an endpoint, with the role <see cref="CommunicationRole.Client"/>. <see cref="ChannelCreated"/> is raised before the
/// new channel carries any datagram, so a handler that attaches a <see cref="ProtocolOrchestrator"/> sees all of its traffic. <see cref="MaxChannels"/>
/// and <see cref="MaxChannelsPerAddress"/> bound the channels. The server closes no channel by itself, so a server that faces untrusted peers sets both
/// and closes idle channels, as <c>KademliaNode</c> does.</para>
/// <para>An owner that closes an idle channel retires it first with <see cref="ProtocolChannel.TryRetire"/>, which fails while the channel is in use,
/// and passes it to <see cref="CloseChannelAsync"/> only if that succeeded. A channel is in use from the arrival of a datagram until its handlers have
/// it, and for as long as a <see cref="ProtocolOrchestrator"/> is answering it, so such a close cuts off no answer. A datagram that arrives for a
/// retired channel is not given to it. The server closes that channel and gives the datagram to a new one.</para>
/// <para>A channel is forgotten as soon as it starts closing, whether <see cref="CloseChannelAsync"/>, its own <see cref="ProtocolChannel.CloseAsync"/> or a
/// <see cref="ProtocolOrchestrator.FinishAsync"/> closed it, and <see cref="ChannelDestroyed"/> is raised once it has closed. A later datagram from that
/// endpoint creates a new channel. Endpoints are compared as given, so an IPv4 peer and its IPv4-mapped IPv6 form are different endpoints and
/// addresses.</para>
/// <para>The server makes one channel change at a time. Handlers of <see cref="ChannelCreated"/>, and of <see cref="ChannelDestroyed"/> when
/// <see cref="CloseChannelAsync"/> closed the channel, run during that change, so a handler that calls <see cref="GetChannelAsync"/> or
/// <see cref="CloseChannelAsync"/>, or waits for work that does, deadlocks the server. Start such work on its own task without waiting for it. The
/// channels that <see cref="Stop"/> closes are forgotten first, outside any change.</para>
/// </remarks>
public class UDPServer : AsyncDisposable {
	// Windows reports a datagram that reached no listener on the socket's next receive unless this control code turns the report off
	private const int SIO_UDP_CONNRESET = -1744830452;

	/// <summary>
	/// Raised on the creating thread for a new channel, before the channel carries any datagram. A handler must not call <see cref="GetChannelAsync"/> or
	/// <see cref="CloseChannelAsync"/>, or wait for work that does.
	/// </summary>
	public event EventHandlerEx<UDPServerChannel> ChannelCreated;

	/// <summary>Raised once for every channel, on the thread that closed it, after it has been forgotten and closed.</summary>
	public event EventHandlerEx<UDPServerChannel> ChannelDestroyed;

	private readonly IPEndPoint _requestedEndpoint;
	private readonly SynchronizedDictionary<IPEndPoint, UDPServerChannel> _channels;
	private readonly Dictionary<IPAddress, int> _addressChannels;
	private readonly AsyncSynchronizedGate _channelChanges;
	private readonly Synchronized<ServerRun> _run;

	/// <summary>Creates a server that will listen on <paramref name="port"/> of every local IPv4 address.</summary>
	public UDPServer(int port)
		: this(new IPEndPoint(IPAddress.Any, port)) {
	}

	/// <summary>
	/// Creates a server that will listen on <paramref name="localEndpoint"/>, whose port 0 lets the system choose a port when <see cref="RunAsync"/> binds.
	/// </summary>
	public UDPServer(IPEndPoint localEndpoint) {
		// The server starts stopped and without channels
		Guard.ArgumentNotNull(localEndpoint, nameof(localEndpoint));
		_requestedEndpoint = localEndpoint;
		_channels = new SynchronizedDictionary<IPEndPoint, UDPServerChannel>();
		_addressChannels = new Dictionary<IPAddress, int>();
		_channelChanges = new AsyncSynchronizedGate();
		_run = new Synchronized<ServerRun>(null);
	}

	/// <summary>A snapshot of the open channels.</summary>
	public IEnumerable<UDPServerChannel> Channels {
		get {
			// The channels are copied under the read scope, so no change is seen half done
			using (_channels.EnterReadScope())
				return _channels.Values.ToArray();
		}
	}

	/// <summary>The port the server was created with, which is 0 when the system chooses the port.</summary>
	public int Port => _requestedEndpoint.Port;

	/// <summary>The endpoint the socket is bound to while the server runs, otherwise the endpoint it was created with.</summary>
	public IPEndPoint LocalEndpoint => _run.Value?.LocalEndpoint ?? _requestedEndpoint;

	/// <summary>Whether the socket is bound and datagrams are being served.</summary>
	public bool Running => _run.Value is not null;

	/// <summary>
	/// The most channels the server keeps at once, which is unlimited by default. While the server has this many, a datagram from a new endpoint is
	/// dropped and <see cref="GetChannelAsync"/> fails with a <see cref="ProtocolException"/>.
	/// </summary>
	public int MaxChannels { get; init; } = int.MaxValue;

	/// <summary>
	/// The most channels the server keeps at once for the endpoints of one IP address, which is unlimited by default. While an address has this many, a
	/// datagram from a new endpoint of that address is dropped and <see cref="GetChannelAsync"/> fails with a <see cref="ProtocolException"/>.
	/// </summary>
	public int MaxChannelsPerAddress { get; init; } = int.MaxValue;

	/// <summary>Binds the socket, then routes datagrams to their channels until <see cref="Stop"/> or disposal, and finally closes every channel.</summary>
	/// <remarks>The socket is bound before this method returns, so a bind failure is thrown here rather than from the returned task.</remarks>
	public Task RunAsync() {
		// Bind before returning, so callers can read the bound endpoint at once
		ServerRun run;
		using (_run.EnterWriteScope()) {
			Guard.Ensure(_run.Value is null, "Already running");
			var socket = new UdpClient(_requestedEndpoint);
			if (OperatingSystem.IsWindows())
				socket.Client.IOControl((IOControlCode)SIO_UDP_CONNRESET, new byte[] { 0, 0, 0, 0 }, null);
			run = new ServerRun(socket, (IPEndPoint)socket.Client.LocalEndPoint, new CancellationTokenSource(),
				new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
			_run.Value = run;
		}

		// The bound socket is then served on a worker until the run is stopped
		return Task.Run(async () => {
			try {
				// Route every datagram until stopped
				while (!run.StopTrigger.IsCancellationRequested) {
					UdpReceiveResult datagram;
					try {
						datagram = await run.Socket.ReceiveAsync(run.StopTrigger.Token);
					} catch (OperationCanceledException) {
						break;
					} catch (SocketException error) when (error.SocketErrorCode is SocketError.OperationAborted && run.StopTrigger.IsCancellationRequested) {
						// A stop that reaches the socket while a receive is starting is reported as an aborted operation instead of a cancellation
						break;
					} catch (SocketException error) when (error.SocketErrorCode is SocketError.ConnectionReset or SocketError.NetworkReset) {
						// A peer that went away, or a datagram whose time to live ran out, is no reason to stop serving the others
						continue;
					}

					// Datagrams from an endpoint that is not accepted are dropped, and its channel is closed once acceptance is withdrawn. So is a datagram
					// from a new endpoint at the channel limit. A failure to route one datagram, such as a failing channel handler, leaves the others served.
					var routingFailure = await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => {
						if (!IsEndpointAccepted(datagram.RemoteEndPoint)) {
							if (_channels.TryGetValue(datagram.RemoteEndPoint, out var withdrawnChannel))
								await CloseChannelAsync(withdrawnChannel);
							return;
						}
						// A channel that was retired takes no datagram, so it is closed and the datagram goes to the endpoint's next channel
						while (true) {
							var channel = await GetChannelAsync(datagram.RemoteEndPoint, CommunicationRole.Server);
							if (channel is null || channel.TryInjectIncomingBytes(datagram.Buffer))
								break;
							await CloseChannelAsync(channel);
						}
					});
					if (routingFailure is not null)
						SystemLog.Exception(routingFailure, $"Failed to route a datagram from {datagram.RemoteEndPoint}");
				}
			} finally {
				// No channel can be created once the run is cleared, then the channels it served are closed one by one, which destroys them, and the
				// socket is released
				UDPServerChannel[] channels;
				using (await _channelChanges.EnterScopeAsync()) {
					_run.Value = null;
					using (_channels.EnterWriteScope()) {
						channels = _channels.Values.ToArray();
						_channels.Clear();
						_addressChannels.Clear();
					}
				}
				foreach (var channel in channels) {
					var closeFailure = await Tools.Exceptions.ExecuteCapturingExceptionAsync(channel.CloseAsync);
					if (closeFailure is not null)
						SystemLog.Exception(closeFailure, $"Failed to close the UDP channel of {channel.Endpoint}");
				}
				run.Socket.Dispose();
				run.Ended.SetResult();
			}
		});
	}

	/// <summary>Ends <see cref="RunAsync"/>, which then closes every channel and releases the socket.</summary>
	/// <remarks>The run's task completes without a fault at whatever moment the stop arrives, also while the socket is starting a receive.</remarks>
	public void Stop() {
		// Only a running server stops, and its loop releases what it holds
		var run = _run.Value;
		Guard.Ensure(run is not null, "Not running");
		run.StopTrigger.Cancel();
	}

	/// <summary>Returns the channel of <paramref name="remoteEndpoint"/>, creating, opening and announcing it first when there is none.</summary>
	/// <remarks>A channel created here has the local role <see cref="CommunicationRole.Client"/>. The server must be running.</remarks>
	public Task<UDPServerChannel> GetChannelAsync(IPEndPoint remoteEndpoint) => GetChannelAsync(remoteEndpoint, CommunicationRole.Client);

	/// <summary>
	/// Closes <paramref name="channel"/>, which forgets it and raises <see cref="ChannelDestroyed"/>. A channel that the server already forgot is left
	/// alone.
	/// </summary>
	public async Task CloseChannelAsync(UDPServerChannel channel) {
		// Only the channel still registered for its endpoint is closed here, as one channel change, and its close forgets it
		Guard.ArgumentNotNull(channel, nameof(channel));
		using (await _channelChanges.EnterScopeAsync()) {
			if (_channels.TryGetValue(channel.Endpoint, out var registered) && ReferenceEquals(registered, channel))
				await channel.CloseAsync();
		}
	}

	/// <summary>Whether datagrams from <paramref name="endpoint"/> are served. Every endpoint is accepted unless a subclass decides otherwise.</summary>
	protected virtual bool IsEndpointAccepted(IPEndPoint endpoint) => true;

	/// <summary>Template hook called before <see cref="ChannelCreated"/> is raised.</summary>
	protected virtual void OnChannelCreated(UDPServerChannel channel) {
	}

	/// <summary>Template hook called before <see cref="ChannelDestroyed"/> is raised.</summary>
	protected virtual void OnChannelDestroyed(UDPServerChannel channel) {
	}

	/// <summary>Announces a new channel on the calling thread, before the channel carries any datagram.</summary>
	protected void NotifyChannelCreated(UDPServerChannel channel) {
		// The template hook runs before the event handlers
		OnChannelCreated(channel);
		ChannelCreated?.Invoke(channel);
	}

	/// <summary>Announces a channel that was closed and forgotten.</summary>
	protected void NotifyChannelDestroyed(UDPServerChannel channel) {
		// The template hook runs before the event handlers
		OnChannelDestroyed(channel);
		ChannelDestroyed?.Invoke(channel);
	}

	/// <summary>Stops a running server and waits until it has closed its channels and released its socket.</summary>
	protected override async ValueTask DisposeInternalAsync() {
		// A running server is stopped, and disposal waits until its loop has released everything
		var run = _run.Value;
		if (run is null)
			return;
		run.StopTrigger.Cancel();
		await run.Ended.Task;
	}

	/// <summary>
	/// Returns the channel of <paramref name="remoteEndpoint"/>, creating, opening and announcing it with <paramref name="localRole"/> first when there is
	/// none. A datagram from a new endpoint at <see cref="MaxChannels"/> or at its address's <see cref="MaxChannelsPerAddress"/> gets null.
	/// </summary>
	private async Task<UDPServerChannel> GetChannelAsync(IPEndPoint remoteEndpoint, CommunicationRole localRole) {
		// Most datagrams belong to a channel that already exists
		Guard.ArgumentNotNull(remoteEndpoint, nameof(remoteEndpoint));
		if (_channels.TryGetValue(remoteEndpoint, out var channel))
			return channel;

		// Channels are created one at a time and published only once their handlers are attached, so no datagram reaches a channel before them.
		// At either limit a datagram from a new endpoint gets no channel, and a channel asked for is refused. Only this change adds channels, so the
		// counts cannot rise between the check and the addition.
		using (await _channelChanges.EnterScopeAsync()) {
			if (_channels.TryGetValue(remoteEndpoint, out channel))
				return channel;
			Guard.Ensure(Running, "Not running");
			string refusal;
			using (_channels.EnterReadScope())
				refusal = _channels.Count >= MaxChannels
					? $"The server already has its limit of {MaxChannels} channels"
					: _addressChannels.GetValueOrDefault(remoteEndpoint.Address) >= MaxChannelsPerAddress
						? $"The server already has its limit of {MaxChannelsPerAddress} channels for {remoteEndpoint.Address}"
						: null;
			if (refusal is not null)
				return localRole == CommunicationRole.Server ? null : throw new ProtocolException(refusal);
			channel = new UDPServerChannel(this, remoteEndpoint, localRole);
			await channel.OpenAsync();
			NotifyChannelCreated(channel);
			using (_channels.EnterWriteScope()) {
				_channels.Add(remoteEndpoint, channel);
				_addressChannels[remoteEndpoint.Address] = _addressChannels.GetValueOrDefault(remoteEndpoint.Address) + 1;
			}
			return channel;
		}
	}

	#region Inner Types

	/// <summary>
	/// The <see cref="ProtocolChannel"/> of one remote endpoint of a <see cref="UDPServer"/>. It sends through the server's socket, and the server feeds it
	/// the datagrams that endpoint sends, so it runs no receive loop of its own.
	/// </summary>
	public class UDPServerChannel : ProtocolChannel {
		private readonly UDPServer _server;
		private readonly Synchronized<bool> _destroyed;

		/// <summary>Creates the channel of <paramref name="endpoint"/> on <paramref name="server"/>.</summary>
		internal UDPServerChannel(UDPServer server, IPEndPoint endpoint, CommunicationRole localRole) {
			// The server owns the socket the channel sends through
			_server = server;
			_destroyed = new Synchronized<bool>(false);
			Endpoint = endpoint;
			LocalRole = localRole;
		}

		/// <summary>The remote endpoint this channel exchanges datagrams with.</summary>
		public IPEndPoint Endpoint { get; }

		/// <summary>
		/// <see cref="CommunicationRole.Server"/> when the remote endpoint's datagram created the channel, otherwise <see cref="CommunicationRole.Client"/>.
		/// </summary>
		public override CommunicationRole LocalRole { get; }

		/// <summary>An open channel can send, for UDP has no connection to lose.</summary>
		public override bool IsConnectionAlive() => State == ProtocolChannelState.Open;

		/// <summary>Raises the received bytes of a datagram the server routed to this channel, unless the channel is retired.</summary>
		/// <returns>False when the channel is retired, in which case nothing was raised.</returns>
		internal bool TryInjectIncomingBytes(byte[] bytes) {
			// The channel is in use while the datagram is handed over, so it is not retired between the check and the raising. An empty datagram
			// carries nothing to raise.
			if (!TryEnterUseScope(out var use))
				return false;
			using (use)
				if (bytes?.Length > 0)
					NotifyReceivedBytes(bytes);
			return true;
		}

		/// <summary>Nothing to open, for the server owns the socket.</summary>
		protected override Task OpenInternalAsync() => Task.CompletedTask;

		/// <summary>Nothing to close, for the server owns the socket.</summary>
		protected override Task CloseInternalAsync() => Task.CompletedTask;

		/// <summary>Has the server forget the channel as it starts closing, however the close began, so its endpoint's next datagram gets a new channel.</summary>
		protected override void OnClosing() {
			// A channel that the server replaced or cleared is no longer registered, and its place for its address is given back with it
			using (_server._channels.EnterWriteScope()) {
				if (!_server._channels.TryGetValue(Endpoint, out var registered) || !ReferenceEquals(registered, this))
					return;
				_server._channels.Remove(Endpoint);
				if (--_server._addressChannels[Endpoint.Address] == 0)
					_server._addressChannels.Remove(Endpoint.Address);
			}
		}

		/// <summary>Raises the server's <see cref="ChannelDestroyed"/> once the channel has closed, even when two closes overlap.</summary>
		protected override void OnClosed() {
			// Only the first close announces the channel
			using (_destroyed.EnterWriteScope()) {
				if (_destroyed.Value)
					return;
				_destroyed.Value = true;
			}
			_server.NotifyChannelDestroyed(this);
		}

		/// <summary>Starts no loop, for the server routes this channel's datagrams to it.</summary>
		protected override void StartReceiveLoop() {
		}

		/// <summary>Never called, since the channel runs no receive loop.</summary>
		protected override Task<byte[]> ReceiveBytesInternalAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

		/// <summary>Sends one datagram to <see cref="Endpoint"/> through the server's socket, and fails when the server has stopped.</summary>
		protected override async Task<bool> TrySendBytesInternalAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) {
			// A stopped server has no socket, and a send that fails or is cut short reports false
			var run = _server._run.Value;
			if (run is null)
				return false;
			try {
				return await run.Socket.SendAsync(bytes, Endpoint, cancellationToken) == bytes.Length;
			} catch (Exception error) when (error is SocketException or ObjectDisposedException or OperationCanceledException) {
				return false;
			}
		}
	}

	/// <summary>The state of one <see cref="RunAsync"/>: the bound socket and endpoint, the trigger that stops it and the completion raised when it has ended.</summary>
	/// <param name="Socket">The bound socket every channel sends through.</param>
	/// <param name="LocalEndpoint">The endpoint the socket is bound to.</param>
	/// <param name="StopTrigger">Cancelled to end the run.</param>
	/// <param name="Ended">Completed once the run has closed its channels and released its socket.</param>
	private sealed record ServerRun(UdpClient Socket, IPEndPoint LocalEndpoint, CancellationTokenSource StopTrigger, TaskCompletionSource Ended);

	#endregion

}
