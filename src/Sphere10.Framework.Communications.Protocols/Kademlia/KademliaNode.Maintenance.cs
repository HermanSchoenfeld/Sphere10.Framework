// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Communications.Protocols;

// The node's periodic work, which is the loop that runs from its start to its disposal, and the bucket refresh the loop starts beside the
// republication, the expiry and the channel sweep that other parts own.
public sealed partial class KademliaNode {
	// The longest the maintenance loop sleeps before it looks at its deadlines again, as a timer takes no longer wait
	private static readonly TimeSpan LongestWait = TimeSpan.FromHours(1);

	private readonly AsyncAutoResetEvent _wake;

	/// <summary>Refreshes every bucket that had no lookup for <paramref name="idleTime"/>, with a lookup of a random identifier in its range.</summary>
	public async Task RefreshBucketsAsync(TimeSpan idleTime, CancellationToken cancellationToken = default) {
		// Each lookup records itself in its bucket, which then waits another interval
		CheckOpen();
		var idleSince = Now - idleTime;
		foreach (var bucket in RoutingTable.Buckets.Where(x => x.LastLookup <= idleSince))
			await LookupAsync(bucket.Prefix.RandomWithPrefix(bucket.Depth), false, cancellationToken);
	}

	// The node's periodic work, which runs from the node's start until its disposal. At every maintenance interval it removes expired copies and
	// starts a refresh of the buckets and a republication of the pairs, and at every request timeout it starts a sweep of idle channels, so a channel
	// that carried no valid message closes soon after its deadline. Each of the three runs on its own, so that none waits behind another.
	private async Task RunMaintenanceAsync() {
		// Real time paces the loop, and the first of each run is due one interval after the start
		var clock = Stopwatch.StartNew();
		var maintenanceDue = Settings.MaintenanceInterval;
		var sweepDue = Settings.RequestTimeout;
		var refresh = Task.CompletedTask;
		var republication = Task.CompletedTask;
		var sweep = Task.CompletedTask;
		while (true) {
			// The loop sleeps until its next deadline, and disposal wakes it to end
			var untilDue = (maintenanceDue < sweepDue ? maintenanceDue : sweepDue) - clock.Elapsed;
			if (untilDue > TimeSpan.Zero)
				await _wake.WaitAsync(untilDue < LongestWait ? untilDue : LongestWait);
			if (_shutdownToken.IsCancellationRequested)
				break;

			// Expiry is quick and local, so it runs here, where no lookup holds it up. Refreshes and republishes ask the network, and a run of either
			// that is still doing so makes this one skip it, without holding up the other.
			if (clock.Elapsed >= maintenanceDue) {
				maintenanceDue = clock.Elapsed + Settings.MaintenanceInterval;
				try {
					ExpireValues();
				} catch (Exception error) {
					if (!_shutdownToken.IsCancellationRequested)
						_logger.Exception(error, $"Expiring the copies of Kademlia node {ID} failed");
				}
				if (refresh.IsCompleted)
					refresh = StartRunAsync("Refreshing the buckets", () => RefreshBucketsAsync(Settings.BucketRefreshInterval, _shutdownToken));
				if (republication.IsCompleted)
					republication = StartRunAsync("Republishing the pairs", () => RepublishAsync(_shutdownToken));
			}

			// A sweep that is still running makes this one skip, and a channel in use stays open
			if (clock.Elapsed >= sweepDue) {
				sweepDue = clock.Elapsed + Settings.RequestTimeout;
				if (sweep.IsCompleted)
					sweep = StartRunAsync("Closing the idle channels", CloseIdleChannelsAsync);
			}
		}

		// The runs in flight end with the loop, so disposal waits for them as it waits for the loop
		await Task.WhenAll(refresh, republication, sweep);

		// Starts a run on its own task, which logs the run's failure unless the node's disposal caused it
		Task StartRunAsync(string description, Func<Task> work)
			=> Task.Run(async () => {
				try {
					// Disposal ends the run
					await work();
				} catch (Exception error) {
					if (!_shutdownToken.IsCancellationRequested)
						_logger.Exception(error, $"{description} of Kademlia node {ID} failed");
				}
			});
	}
}
