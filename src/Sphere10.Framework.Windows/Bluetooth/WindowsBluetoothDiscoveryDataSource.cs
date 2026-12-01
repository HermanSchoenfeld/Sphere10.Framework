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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>
/// A search for Bluetooth devices in range, which serves each device as it is found. Each step is one round of the search lasting
/// <see cref="RoundTime"/>, and the rounds follow one another until <see cref="SearchTime"/> has passed. A device is served once, as the round
/// that first found it reported it.
/// </summary>
/// <remarks>A round cannot be interrupted once Windows has begun it, so <see cref="SteppedDataSourceBase{TResult}.Cancel"/> takes effect when
/// the round in progress ends, at most <see cref="RoundTime"/> later.</remarks>
public class WindowsBluetoothDiscoveryDataSource : SteppedDataSourceBase<WindowsBluetoothDiscoveredDevice> {
	/// <summary>How long one round lasts: two inquiry units, which is long enough for a device that scans at the usual interval to answer.</summary>
	public static readonly TimeSpan RoundTime = TimeSpan.FromMilliseconds(2560);

	private readonly SynchronizedObject _state = new();
	private readonly HashSet<BluetoothAddress> _found = new();
	private readonly Stopwatch _elapsed = new();

	/// <summary>Creates a dormant search. Nothing is sent until <see cref="SteppedDataSourceBase{TResult}.StartAsync"/> or a refresh.</summary>
	/// <param name="radioAddress">The radio to search with, or null for the first radio.</param>
	/// <param name="searchTime">How long to search.</param>
	/// <param name="scheduler">The started scheduler that times the rounds, or null for the process-wide asynchronous scheduler.</param>
	public WindowsBluetoothDiscoveryDataSource(BluetoothAddress? radioAddress, TimeSpan searchTime, Scheduler scheduler = null)
		: base(scheduler) {
		Guard.Argument(searchTime > TimeSpan.Zero, nameof(searchTime), "A search lasts a positive time.");
		RadioAddress = radioAddress;
		SearchTime = searchTime;
	}

	/// <summary>The radio the search uses, or null for the first radio.</summary>
	public BluetoothAddress? RadioAddress { get; }

	/// <summary>How long the search lasts.</summary>
	public TimeSpan SearchTime { get; }

	/// <summary>How long the search has run, up to <see cref="SearchTime"/>.</summary>
	public TimeSpan Elapsed {
		get {
			// The clock starts with the first round.
			using (_state.EnterReadScope())
				return _elapsed.Elapsed < SearchTime ? _elapsed.Elapsed : SearchTime;
		}
	}

	/// <summary>Whether time is left for another round.</summary>
	protected override bool HasMoreSteps {
		get {
			// A round that would start after the search time is not run.
			using (_state.EnterReadScope())
				return _elapsed.Elapsed < SearchTime;
		}
	}

	/// <summary>Runs one round and returns the devices it found for the first time.</summary>
	protected override async Task<WindowsBluetoothDiscoveredDevice[]> RunStepAsync(CancellationToken cancellationToken) {
		// The first round starts the clock.
		using (_state.EnterWriteScope())
			if (!_elapsed.IsRunning)
				_elapsed.Start();

		// Windows' round runs to its end; a cancellation meanwhile discards what it found.
		var answered = await SearchRoundAsync(cancellationToken).ConfigureAwait(false);
		cancellationToken.ThrowIfCancellationRequested();
		var foundUtc = DateTime.UtcNow;
		using (_state.EnterWriteScope())
			return answered.Where(device => _found.Add(device.Address)).Select(device => new WindowsBluetoothDiscoveredDevice(device, foundUtc)).ToArray();
	}

	/// <summary>Runs one round of the search on the chosen radio. A test overrides it to search without a radio.</summary>
	protected virtual Task<WindowsBluetoothDevice[]> SearchRoundAsync(CancellationToken cancellationToken)
		=> Tools.Windows.Bluetooth.SearchDevicesAsync(RadioAddress, RoundTime, cancellationToken);
}
