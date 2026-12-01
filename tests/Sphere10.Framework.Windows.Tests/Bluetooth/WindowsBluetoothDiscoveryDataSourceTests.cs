// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Windows.Bluetooth;

namespace Sphere10.Framework.Windows.Tests;

/// <summary>A search's rounds, each device served once and the end of the search, with a radio whose answers each round are scripted.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class WindowsBluetoothDiscoveryDataSourceTests {
	private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

	[Test]
	public async Task EachDeviceIsServedOnceAsTheRoundThatFirstFoundItReportedIt() {
		// The headphones answer twice and the speaker once; the search ends when its time has passed
		var headphones = Device("88:C9:E8:3A:71:0C", "WH-1000XM5");
		var speaker = Device("B8:F6:53:0E:44:A1", string.Empty);
		await using var search = new ScriptedDiscovery(TimeSpan.FromMilliseconds(300), new[] { headphones }, new[] { headphones, speaker },
			Array.Empty<WindowsBluetoothDevice>());
		await search.StartAsync();
		await search.Finished.WaitAsync(Patience);
		Assert.That(search.Results.Select(found => found.Device.Name), Is.EqualTo(new[] { "WH-1000XM5", string.Empty }));
		Assert.That(search.Results[0].FoundUtc, Is.LessThanOrEqualTo(search.Results[1].FoundUtc));
		Assert.That(search.RoundsRun, Is.GreaterThanOrEqualTo(3));
		Assert.That((search.HasEnded, search.Elapsed), Is.EqualTo((true, search.SearchTime)), "A finished search reports its whole time.");

		// The served rows are the results
		var rows = await Tools.DataSources.ReadAllAsync(search);
		Assert.That(rows.Select(row => row.Device.Address), Is.EqualTo(new[] { headphones.Address, speaker.Address }));
	}

	[Test]
	public async Task CancellingKeepsWhatTheSearchFound() {
		// An hour's search is cancelled after its first round
		var phone = Device("5C:E9:1E:70:2B:9D", string.Empty);
		await using var search = new ScriptedDiscovery(TimeSpan.FromHours(1), new[] { phone });
		await search.StartAsync();
		search.Cancel();
		await search.Finished.WaitAsync(Patience);
		Assert.That(search.Results.Select(found => found.Device), Is.EqualTo(new[] { phone }));
		Assert.That(search.Elapsed, Is.LessThan(search.SearchTime));
	}

	[Test]
	public void ASearchLastsAPositiveTime()
		=> Assert.That(() => new WindowsBluetoothDiscoveryDataSource(null, TimeSpan.Zero), Throws.InstanceOf<ArgumentException>());

	// A device the scripted radio reports, remembered or not.
	private static WindowsBluetoothDevice Device(string address, string name)
		=> new(BluetoothAddress.Parse(address), name, new BluetoothClassOfDevice(0x240418), false, false, false, null, null, default, string.Empty);

	#region Inner Types

	// A search whose rounds answer from a script instead of a radio; rounds beyond the script find nothing.
	private sealed class ScriptedDiscovery : WindowsBluetoothDiscoveryDataSource {
		private readonly Queue<WindowsBluetoothDevice[]> _rounds;
		private int _roundsRun;

		/// <summary>A search of the given time whose rounds answer with the devices of each array in turn.</summary>
		public ScriptedDiscovery(TimeSpan searchTime, params WindowsBluetoothDevice[][] rounds)
			: base(null, searchTime) => _rounds = new Queue<WindowsBluetoothDevice[]>(rounds);

		/// <summary>How many rounds the search has run.</summary>
		public int RoundsRun => Volatile.Read(ref _roundsRun);

		/// <summary>Answers with the next scripted round.</summary>
		protected override Task<WindowsBluetoothDevice[]> SearchRoundAsync(CancellationToken cancellationToken) {
			// Rounds run one at a time, so the script needs no lock.
			Interlocked.Increment(ref _roundsRun);
			return Task.FromResult(_rounds.Count > 0 ? _rounds.Dequeue() : Array.Empty<WindowsBluetoothDevice>());
		}
	}

	#endregion
}
