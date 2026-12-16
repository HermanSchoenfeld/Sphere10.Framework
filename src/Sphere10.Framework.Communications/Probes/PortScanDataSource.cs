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
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Finds which TCP ports of a host accept connections. Each step tries to connect to the next <see cref="ConcurrentConnections"/> ports
/// at once and adds the ports that are open, or every port tried when <see cref="IncludeUnopened"/> is set. Every port is counted
/// by its outcome whether it is added or not. Nothing is sent on a connection that opens.
/// </summary>
/// <remarks>The host's name is resolved once, by the first step. Start the probe with <see cref="SteppedDataSourceBase{TResult}.StartAsync"/>.</remarks>
public class PortScanDataSource : NetworkProbeDataSourceBase<NetworkPortProbeResult> {
	/// <summary>How many ports one step tries at once.</summary>
	public const int ConcurrentConnections = 64;

	/// <summary>How long the lookup of the host's name may take.</summary>
	public static readonly TimeSpan NameLookupTimeout = TimeSpan.FromSeconds(5);
	private readonly int[] _ports;

	// The counts are added after each step and read from any thread, so they change together under one scope
	private readonly SynchronizedObject _counts = new();
	private int _scanned;
	private int _open;
	private int _closed;
	private int _unanswered;

	/// <summary>Creates a dormant scan of a host's ports.</summary>
	/// <param name="host">The name or the address whose ports are tried.</param>
	/// <param name="ports">The ports to try, each from 1 to 65,535. They are tried in ascending order, each once.</param>
	/// <param name="timeout">How long each port is given to answer.</param>
	/// <param name="includeUnopened">Whether ports that refused the connection or did not answer are results as well as open ones.</param>
	/// <param name="scheduler">The started scheduler that times the steps, or null for the process-wide asynchronous scheduler.</param>
	public PortScanDataSource(string host, int[] ports, TimeSpan timeout, bool includeUnopened = false, Scheduler scheduler = null)
		: base(scheduler) {
		// The inputs of a run never change, so they are checked once and the ports are copied.
		Guard.ArgumentNotNullOrWhitespace(host, nameof(host));
		Guard.ArgumentNotNull(ports, nameof(ports));
		Guard.Argument(ports.Length > 0 && ports.All(port => port is >= 1 and <= 65535), nameof(ports), "Give at least one port, each from 1 to 65535.");
		Guard.Argument(timeout > TimeSpan.Zero, nameof(timeout), "Specify a positive connection timeout.");
		Host = host.Trim();
		Timeout = timeout;
		IncludeUnopened = includeUnopened;
		_ports = ports.Distinct().OrderBy(port => port).ToArray();
	}

	/// <summary>The name or the address whose ports are tried.</summary>
	public string Host { get; }

	/// <summary>The address the host's name resolved to. Null until the first step has resolved it.</summary>
	public IPAddress Address { get; private set; }

	/// <summary>How long each port is given to answer.</summary>
	public TimeSpan Timeout { get; }

	/// <summary>Whether ports that refused the connection or did not answer are results as well as open ones.</summary>
	public bool IncludeUnopened { get; }

	/// <summary>How many ports the run tries.</summary>
	public int TotalPorts => _ports.Length;

	/// <summary>How many ports were tried so far.</summary>
	public int ScannedPorts {
		get {
			using (_counts.EnterReadScope())
				return _scanned;
		}
	}

	/// <summary>How many of the ports tried so far accepted the connection.</summary>
	public int OpenPorts {
		get {
			using (_counts.EnterReadScope())
				return _open;
		}
	}

	/// <summary>How many of the ports tried so far refused the connection.</summary>
	public int ClosedPorts {
		get {
			using (_counts.EnterReadScope())
				return _closed;
		}
	}

	/// <summary>How many of the ports tried so far did not answer in time.</summary>
	public int UnansweredPorts {
		get {
			using (_counts.EnterReadScope())
				return _unanswered;
		}
	}

	/// <summary>Whether ports are left to try.</summary>
	protected override bool HasMoreSteps => ScannedPorts < _ports.Length;

	/// <summary>Tries the next ports at once and returns those that are results.</summary>
	protected override async Task<NetworkPortProbeResult[]> RunStepAsync(CancellationToken cancellationToken) {
		// The host's name is resolved once, before the first port.
		Address ??= await ResolveHostAsync(Host, NameLookupTimeout, cancellationToken).ConfigureAwait(false);

		// The ports of one step are tried together, and the step ends when the slowest of them has answered or run out of time.
		var address = Address;
		var batch = _ports.Skip(ScannedPorts).Take(ConcurrentConnections).ToArray();
		var outcomes = await Task.WhenAll(batch.Select(port => Tools.Network.ProbeTcpPortAsync(address, port, Timeout, cancellationToken))).ConfigureAwait(false);

		// Every port is counted by its outcome, also when only open ports are results.
		using (_counts.EnterWriteScope()) {
			_open += outcomes.Count(outcome => outcome.State == NetworkPortState.Open);
			_closed += outcomes.Count(outcome => outcome.State == NetworkPortState.Closed);
			_unanswered += outcomes.Count(outcome => outcome.State == NetworkPortState.NoReply);
			_scanned += outcomes.Length;
		}
		return IncludeUnopened ? outcomes : outcomes.Where(outcome => outcome.State == NetworkPortState.Open).ToArray();
	}
}
