// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Looks up a WHOIS record the way a person does. Each step asks one server, beginning with <see cref="FirstServer"/>, and adds its
/// answer. The next step asks the server that answer refers to, until an answer refers nowhere new or <see cref="MaximumServers"/>
/// were asked. The last answer is the most specific.
/// </summary>
/// <remarks>Which server follows an answer is decided by <c>Tools.Network.FindNextWhoisServer</c>. Start the probe with
/// <see cref="SteppedDataSourceBase{TResult}.StartAsync"/>.</remarks>
public class WhoisDataSource : NetworkProbeDataSourceBase<NetworkWhoisResult> {
	/// <summary>Creates a dormant WHOIS lookup.</summary>
	/// <param name="query">What to ask about, such as a registered domain name or an IP address, in ASCII.</param>
	/// <param name="firstServer">The server asked first, such as whois.iana.org.</param>
	/// <param name="timeout">How long each server may take.</param>
	/// <param name="maximumServers">The most servers to ask, from 1 to 8. One asks the first server only.</param>
	/// <param name="scheduler">The started scheduler that times the steps, or null for the process-wide asynchronous scheduler.</param>
	public WhoisDataSource(string query, string firstServer, TimeSpan timeout, int maximumServers = 4, Scheduler scheduler = null)
		: base(scheduler) {
		// The inputs of a run never change, so they are checked once.
		Guard.ArgumentNotNullOrWhitespace(query, nameof(query));
		Guard.ArgumentNotNullOrWhitespace(firstServer, nameof(firstServer));
		Guard.Argument(timeout > TimeSpan.Zero, nameof(timeout), "Specify a positive WHOIS timeout.");
		Guard.ArgumentInRange(maximumServers, 1, Tools.Network.MaximumWhoisServers, nameof(maximumServers));
		Query = query.Trim();
		FirstServer = firstServer.Trim();
		Timeout = timeout;
		MaximumServers = maximumServers;
	}

	/// <summary>What the servers are asked about.</summary>
	public string Query { get; }

	/// <summary>The server asked first.</summary>
	public string FirstServer { get; }

	/// <summary>How long each server may take.</summary>
	public TimeSpan Timeout { get; }

	/// <summary>The most servers the run asks.</summary>
	public int MaximumServers { get; }

	/// <summary>Whether the answers so far refer to a server that was not asked yet.</summary>
	protected override bool HasMoreSteps => Tools.Network.FindNextWhoisServer(FirstServer, Results, MaximumServers) != null;

	/// <summary>Asks the next server and returns its answer.</summary>
	protected override async Task<NetworkWhoisResult[]> RunStepAsync(CancellationToken cancellationToken) {
		// The answers so far say which server is asked now.
		var server = Tools.Network.FindNextWhoisServer(FirstServer, Results, MaximumServers);
		if (server == null)
			return Array.Empty<NetworkWhoisResult>();
		return new[] { await AskServerAsync(server, cancellationToken).ConfigureAwait(false) };
	}

	/// <summary>Asks one WHOIS server about the query and returns its answer.</summary>
	protected virtual Task<NetworkWhoisResult> AskServerAsync(string server, CancellationToken cancellationToken)
		=> Tools.Network.ReadWhoisAsync(Query, server, Timeout, cancellationToken: cancellationToken);
}
