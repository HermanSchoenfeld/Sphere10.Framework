// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework;
using Sphere10.Framework.Communications;

// ReSharper disable CheckNamespace
namespace Tools;

/// <summary>
/// Network utilities: this computer's addresses and MAC addresses, and single bounded diagnostics against a host (DNS resolution, ping,
/// traceroute, WHOIS and a TCP port probe), each with an explicit timeout. It also decodes one captured DNS message or TLS ClientHello.
/// </summary>
/// <remarks>
/// Each diagnostic runs its whole operation on a worker and ends when it is answered, runs out of time or is cancelled. To run a diagnostic
/// step by step as a data source whose rows arrive while it runs, use the probe sources such as <see cref="PingDataSource"/>.
/// </remarks>
public static class Network {
	/// <summary>The most servers one WHOIS lookup may ask along its referrals.</summary>
	public const int MaximumWhoisServers = 8;

	// TODO: needs refactoring like GetMacAddressses below
	/// <summary>The first IPv4 address of an interface that is not a loopback, tunnel or unknown interface, or null when there is none.</summary>
	public static IPAddress GetNetworkAddress() {
		// HS 2019-02-26: Android specifics refactored out in NET STANDARD 2
		foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces()) {
			switch (adapter.NetworkInterfaceType) {
				case NetworkInterfaceType.Loopback:
				case NetworkInterfaceType.Tunnel:
				case NetworkInterfaceType.Unknown:
					continue;
			}
			foreach (var address in adapter.GetIPProperties().UnicastAddresses)
				if (address.Address.AddressFamily == AddressFamily.InterNetwork)
					return address.Address;
		}
		return null;
	}

	/// <summary>
	/// Finds the first alpha-numerically sorted MAC address out of all MAC Addresses (that aren't loopbacks, tunnels or unknown).
	/// </summary>
	/// <remarks> This can be used as system identifier and handles cases of disabling/enabling NIC's, adding new ones. Will return different only
	/// if NIC is removed.</remarks>
	/// <returns>The MAC address.</returns>
	// EncryptedStringAttribute salts with this value, so it keeps the original unfiltered enumeration (which can yield the empty
	// address of an interface without hardware); filtering it would make values encrypted under the MAC-address policy unreadable.
	public static string GetMacAddressOrDefault() => GetPhysicalAddresses(false, true).Select(ToMacAddressString).OrderBy(address => address).FirstOrDefault();

	/// <summary>
	/// The distinct MAC addresses of this machine's network interfaces (excluding loopbacks, tunnels and unknown interfaces when
	/// <paramref name="ignoreInternalNics"/> is set). Interfaces without a hardware address, such as WAN miniports, virtual switches
	/// and debugger adapters, report an empty or all-zero address that identifies nothing, so they are skipped.
	/// </summary>
	public static IEnumerable<string> GetMacAddresses(bool onlyRunning = false, bool ignoreInternalNics = true)
		=> GetPhysicalAddresses(onlyRunning, ignoreInternalNics)
			.Where(address => address.Any(value => value != 0))
			.Select(ToMacAddressString)
			.Distinct();

	/// <summary>A hardware address as text, in upper-case hexadecimal with a hyphen between bytes, such as 00-1A-2B-3C-4D-5E.</summary>
	public static string ToMacAddressString(byte[] bytes) {
		// Display the physical address in hexadecimal, with a hyphen between bytes.
		var hex = bytes.ToHexString(true).ToUpperInvariant();
		return string.Join("-", Enumerable.Range(0, bytes.Length).Select(index => hex.Substring(index * 2, 2)));
	}

	/// <summary>Performs the complete resolver operation on a worker with an explicit deadline.</summary>
	public static Task<NetworkDnsResult> ResolveHostAsync(string host, TimeSpan timeout, CancellationToken cancellationToken = default) => Task.Run(async () => {
		// The lookup ends at the deadline or with the caller's cancellation, whichever comes first.
		Guard.ArgumentNotNullOrWhitespace(host, nameof(host));
		Guard.Argument(timeout > TimeSpan.Zero, nameof(timeout), "Specify a positive resolver timeout.");
		using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		deadline.CancelAfter(timeout);
		var result = await Dns.GetHostEntryAsync(host, deadline.Token).ConfigureAwait(false);
		return new NetworkDnsResult(result.HostName, result.Aliases, result.AddressList);
	}, cancellationToken);

	/// <summary>Pings with one echo request of 32 data bytes that must not be fragmented, allowed to travel <paramref name="timeToLive"/> hops.</summary>
	public static Task<NetworkProbeObservation> PingAsync(IPAddress address, TimeSpan timeout, int timeToLive = 128, CancellationToken cancellationToken = default)
		=> Task.Run(() => ProbeAsync(address, timeout, timeToLive, "Ping", null, cancellationToken), cancellationToken);

	/// <summary>Pings with an echo request of <paramref name="packetSize"/> data bytes (0 to 65,500). With <paramref name="dontFragment"/> a packet
	/// too large for a link on the way is refused rather than split, which finds the largest packet the path carries.</summary>
	public static Task<NetworkProbeObservation> PingAsync(IPAddress address, TimeSpan timeout, int timeToLive, int packetSize, bool dontFragment,
		CancellationToken cancellationToken = default)
		=> Task.Run(() => ProbeAsync(address, timeout, timeToLive, "Ping", null, cancellationToken, packetSize, dontFragment), cancellationToken);

	/// <summary>Bounded ICMP TTL/hop-limit probes. A missing hop is not evidence that routing stops there.</summary>
	public static Task<NetworkProbeObservation[]> TraceRouteAsync(IPAddress address, int maximumHops, TimeSpan hopTimeout,
		Action<NetworkProbeObservation> receive = null, CancellationToken cancellationToken = default) => Task.Run(async () => {
		// Each hop is one echo request allowed to travel that far, and the route ends where the destination answers.
		Guard.ArgumentNotNull(address, nameof(address));
		Guard.ArgumentInRange(maximumHops, 1, 64, nameof(maximumHops));
		var rows = new List<NetworkProbeObservation>();
		for (var hop = 1; hop <= maximumHops; hop++) {
			cancellationToken.ThrowIfCancellationRequested();
			var row = await ProbeAsync(address, hopTimeout, hop, "Traceroute", hop, cancellationToken).ConfigureAwait(false);
			rows.Add(row);
			receive?.Invoke(row);
			if (row.Status == IPStatus.Success.ToString())
				break;
		}
		return rows.ToArray();
	}, cancellationToken);

	/// <summary>Reads one explicitly selected WHOIS server. Referrals are returned as evidence, never followed automatically.</summary>
	public static Task<NetworkWhoisResult> ReadWhoisAsync(string query, string server, TimeSpan timeout, int maximumCharacters = 65536,
		int port = 43, CancellationToken cancellationToken = default) => Task.Run(async () => {
		// WHOIS takes one line of ASCII, so a query that is not one is refused before anything is sent.
		Guard.ArgumentNotNullOrWhitespace(query, nameof(query));
		Guard.ArgumentNotNullOrWhitespace(server, nameof(server));
		Guard.Argument(query.Length <= 1024 && query.All(character => character is >= ' ' and <= '~'), nameof(query),
			"WHOIS requires a single bounded ASCII query; encode international domains as punycode.");
		Guard.Argument(timeout > TimeSpan.Zero, nameof(timeout), "Specify a positive WHOIS timeout.");
		Guard.ArgumentInRange(maximumCharacters, 1, 1048576, nameof(maximumCharacters));
		Guard.ArgumentInRange(port, 1, 65535, nameof(port));

		// The query is sent on a connection that ends at the deadline or with the caller's cancellation.
		using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		deadline.CancelAfter(timeout);
		using var client = new TcpClient();
		await client.ConnectAsync(server, port, deadline.Token).ConfigureAwait(false);
		await using var stream = client.GetStream();
		await stream.WriteAsync(Encoding.ASCII.GetBytes(query + "\r\n"), deadline.Token).ConfigureAwait(false);

		// The answer is read until the server closes the connection, and one character past the limit says whether it was cut.
		using var reader = new StreamReader(stream, Encoding.UTF8, true, 4096, leaveOpen: true);
		var response = new StringBuilder();
		var buffer = new char[4096];
		while (response.Length <= maximumCharacters) {
			var wanted = Math.Min(buffer.Length, maximumCharacters - response.Length + 1);
			var count = await reader.ReadAsync(buffer.AsMemory(0, wanted), deadline.Token).ConfigureAwait(false);
			if (count == 0)
				break;
			response.Append(buffer, 0, count);
		}
		var limited = response.Length > maximumCharacters;
		if (limited)
			response.Length = maximumCharacters;
		return new NetworkWhoisResult(server, query, response.ToString(), limited);
	}, cancellationToken);

	/// <summary>Reads a WHOIS record the way a person looks one up: asks the first server, then each server the answer refers to, until
	/// an answer refers nowhere new. The last answer is the most specific. Every answer is returned in the order it was read.</summary>
	/// <param name="receive">Called with each answer as it arrives, on a worker thread.</param>
	public static Task<NetworkWhoisResult[]> ReadWhoisChainAsync(string query, string firstServer, TimeSpan timeout, int maximumServers = 4,
		Action<NetworkWhoisResult> receive = null, CancellationToken cancellationToken = default) => Task.Run(async () => {
		// Each answer decides the next server, as FindNextWhoisServer says.
		Guard.ArgumentInRange(maximumServers, 1, MaximumWhoisServers, nameof(maximumServers));
		var results = new List<NetworkWhoisResult>();
		var server = FindNextWhoisServer(firstServer, results.ToArray(), maximumServers);
		while (server != null) {
			var result = await ReadWhoisAsync(query, server, timeout, cancellationToken: cancellationToken).ConfigureAwait(false);
			results.Add(result);
			receive?.Invoke(result);
			server = FindNextWhoisServer(firstServer, results.ToArray(), maximumServers);
		}
		return results.ToArray();
	}, cancellationToken);

	/// <summary>The WHOIS server to ask after the given answers: the first server when there are none, otherwise the server the last answer
	/// refers to. Null when the lookup has ended, because the last answer refers nowhere, refers to a server that was already asked, or
	/// <paramref name="maximumServers"/> were asked.</summary>
	/// <param name="answers">The answers so far, in the order they were read.</param>
	public static string FindNextWhoisServer(string firstServer, NetworkWhoisResult[] answers, int maximumServers) {
		// A lookup asks each server once and no more servers than its caller allows.
		Guard.ArgumentNotNull(answers, nameof(answers));
		var next = answers.Length == 0 ? firstServer : FindWhoisReferral(answers[^1].Response);
		var asked = answers.Any(answer => string.Equals(answer.Server, next, StringComparison.OrdinalIgnoreCase));
		return string.IsNullOrWhiteSpace(next) || answers.Length >= maximumServers || asked ? null : next;
	}

	/// <summary>The WHOIS server an answer refers to, or null when it names none. Registries and registrars name it in different words.</summary>
	public static string FindWhoisReferral(string response) {
		// An answer without text refers nowhere.
		if (string.IsNullOrEmpty(response))
			return null;

		// The first line that names a server in one of the known words gives the referral.
		foreach (var line in response.Split('\n')) {
			var separator = line.IndexOf(':');
			if (separator <= 0)
				continue;
			var name = line[..separator].Trim();
			if (!name.Equals("refer", StringComparison.OrdinalIgnoreCase) && !name.Equals("whois", StringComparison.OrdinalIgnoreCase)
				&& !name.Equals("Registrar WHOIS Server", StringComparison.OrdinalIgnoreCase) && !name.Equals("ReferralServer", StringComparison.OrdinalIgnoreCase))
				continue;
			var value = line[(separator + 1)..].Trim();

			// A referral can be written as an address, such as whois://whois.arin.net. Only plain WHOIS servers are followed.
			if (value.StartsWith("whois://", StringComparison.OrdinalIgnoreCase))
				value = value[8..];
			else if (value.Contains("://", StringComparison.Ordinal))
				continue;
			value = value.TrimEnd('/');
			var port = value.LastIndexOf(':');
			if (port > 0)
				value = value[..port];
			if (value.Length > 0 && Uri.CheckHostName(value) != UriHostNameType.Unknown)
				return value;
		}
		return null;
	}

	/// <summary>Tries one TCP connection to a port and reports whether it was accepted, refused or left unanswered. Nothing is sent
	/// on a connection that opens; it is closed at once.</summary>
	public static Task<NetworkPortProbeResult> ProbeTcpPortAsync(IPAddress address, int port, TimeSpan timeout, CancellationToken cancellationToken = default)
		=> Task.Run(async () => {
			// The attempt ends at the deadline, which is no reply, or with the caller's cancellation, which cancels the probe.
			Guard.ArgumentNotNull(address, nameof(address));
			Guard.ArgumentInRange(port, 1, 65535, nameof(port));
			Guard.Argument(timeout > TimeSpan.Zero, nameof(timeout), "Specify a positive connection timeout.");
			var started = Stopwatch.GetTimestamp();
			using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			deadline.CancelAfter(timeout);
			using var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
			try {
				await socket.ConnectAsync(new IPEndPoint(address, port), deadline.Token).ConfigureAwait(false);
				return new NetworkPortProbeResult(port, NetworkPortState.Open, Stopwatch.GetElapsedTime(started).TotalMilliseconds, string.Empty);
			} catch (SocketException error) when (error.SocketErrorCode == SocketError.ConnectionRefused) {
				return new NetworkPortProbeResult(port, NetworkPortState.Closed, Stopwatch.GetElapsedTime(started).TotalMilliseconds, string.Empty);
			} catch (SocketException error) {
				return new NetworkPortProbeResult(port, NetworkPortState.NoReply, Stopwatch.GetElapsedTime(started).TotalMilliseconds, error.SocketErrorCode.ToString());
			} catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) {
				return new NetworkPortProbeResult(port, NetworkPortState.NoReply, Stopwatch.GetElapsedTime(started).TotalMilliseconds, string.Empty);
			}
		}, cancellationToken);

	/// <summary>Decodes the headers of a captured frame: the link layer, the IPv4 or IPv6 header and the TCP or UDP header. The frame says
	/// where decoding stopped, in <see cref="NetworkFrame.Limit"/>, and holds every layer read before that.</summary>
	/// <param name="linkType">What the frame begins with, as the capture records it.</param>
	/// <param name="frame">The captured bytes.</param>
	public static NetworkFrame DecodeFrame(NetworkLinkType linkType, byte[] frame) => NetworkFrameDecoder.Decode(linkType, frame);

	/// <summary>Projects one complete bounded DNS message; malformed/unsupported input returns false without inferring fields.</summary>
	public static bool TryDecodeDnsMessage(ReadOnlySpan<byte> data, out DnsMessage message) => NetworkProtocolDecoder.TryDns(data, out message);

	/// <summary>Projects a complete ClientHello contained in one captured record. No TCP/record reassembly or payload decryption is implied.</summary>
	public static bool TryDecodeTlsClientHello(ReadOnlySpan<byte> data, out TlsClientHello hello) => NetworkProtocolDecoder.TryClientHello(data, out hello);

	// Sends one echo request and records what came of it, as the ping and traceroute observations both are.
	private static async Task<NetworkProbeObservation> ProbeAsync(IPAddress address, TimeSpan timeout, int timeToLive, string operation, int? hop,
		CancellationToken cancellationToken, int packetSize = 32, bool dontFragment = true) {
		// Inputs the ICMP API cannot take are refused before anything is sent.
		Guard.ArgumentNotNull(address, nameof(address));
		Guard.Argument(timeout > TimeSpan.Zero && timeout.TotalMilliseconds <= int.MaxValue, nameof(timeout), "Specify a supported positive probe timeout.");
		Guard.ArgumentInRange(timeToLive, 1, 255, nameof(timeToLive));
		Guard.ArgumentInRange(packetSize, 0, 65500, nameof(packetSize));

		// The request is timed from just before it is sent, and a hop that does not answer is described as possibly still forwarding.
		var capturedAt = DateTime.UtcNow;
		var started = Stopwatch.GetTimestamp();
		using var ping = new Ping();
		var result = await ping.SendPingAsync(address, timeout, new byte[packetSize], new PingOptions(timeToLive, dontFragment), cancellationToken).ConfigureAwait(false);
		var detail = operation == "Traceroute" ? "ICMP Hop-Limit Probe; Filtered/Timed-Out Hops May Still Forward Traffic" : "ICMP Echo Probe";
		return new NetworkProbeObservation(capturedAt, operation, address.ToString(), result.Address?.ToString() ?? string.Empty,
			hop, result.Status.ToString(), result.Status == IPStatus.Success ? result.RoundtripTime : null, Stopwatch.GetElapsedTime(started).TotalMilliseconds, detail);
	}

	// Raw hardware addresses of the selected interfaces, including the empty address of interfaces without hardware.
	private static IEnumerable<byte[]> GetPhysicalAddresses(bool onlyRunning, bool ignoreInternalNics) {
		// Interfaces that are down, and internal ones, are left out when asked.
		var adapters = NetworkInterface.GetAllNetworkInterfaces().AsEnumerable();
		if (onlyRunning)
			adapters = adapters.Where(adapter => adapter.OperationalStatus == OperationalStatus.Up);
		var internalTypes = new[] { NetworkInterfaceType.Loopback, NetworkInterfaceType.Tunnel, NetworkInterfaceType.Unknown };
		if (ignoreInternalNics)
			adapters = adapters.Where(adapter => !internalTypes.Contains(adapter.NetworkInterfaceType));
		return adapters.Select(adapter => adapter.GetPhysicalAddress().GetAddressBytes());
	}
}
