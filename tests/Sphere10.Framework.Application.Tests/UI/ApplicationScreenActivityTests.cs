// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Application.Tests;

/// <summary>A screen's activity: its running actions and background work, the loading indicator that shows them once they last, and the
/// status line text that a description replaces while its work runs.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ApplicationScreenActivityTests {

	/// <summary>Work shows in the host's loading indicator as soon as it starts when there is no delay, and the indicator goes when it ends.</summary>
	[Test]
	public void WorkShowsInTheHostsLoadingIndicatorUntilItEnds() {
		// A hosted screen whose activity shows work at once.
		using var provider = new ServiceCollection().BuildServiceProvider();
		using var host = new ApplicationScreenHost(provider);
		var screen = new ProbeScreen { Host = host, Title = "Services" };
		using var activity = new ApplicationScreenActivity(screen) { IndicatorDelay = TimeSpan.Zero };
		var indicator = host.UserInterfaceServices.LoadingIndicator;

		// A read names the screen, and ending it turns the indicator off.
		using (activity.EnterBackgroundWork()) {
			Assert.That(activity.IsWorking, Is.True);
			Assert.That(indicator.IsActive, Is.True);
			Assert.That(indicator.Message, Is.EqualTo("Reading Services…"));
		}
		Assert.That(activity.IsWorking, Is.False);
		Assert.That(indicator.IsActive, Is.False);
		Assert.That(activity.Message, Is.Null);
	}

	/// <summary>The indicator shows the latest description, else the innermost action, else a read, and follows nested work as it ends.</summary>
	[Test]
	public void TheIndicatorShowsTheDescriptionThenTheActionThenTheRead() {
		// A hosted screen whose activity shows work at once.
		using var provider = new ServiceCollection().BuildServiceProvider();
		using var host = new ApplicationScreenHost(provider);
		var screen = new ProbeScreen { Host = host, Title = "Disks" };
		using var activity = new ApplicationScreenActivity(screen) { IndicatorDelay = TimeSpan.Zero };
		var indicator = host.UserInterfaceServices.LoadingIndicator;

		// An action names itself, and a description inside it wins.
		var export = activity.EnterAction("Export Snapshot");
		Assert.That(indicator.Message, Is.EqualTo("Export Snapshot…"));
		var scan = activity.EnterBackgroundWork("Scanning Disk 2…");
		Assert.That(indicator.Message, Is.EqualTo("Scanning Disk 2…"));
		Assert.That(activity.Action, Is.EqualTo("Export Snapshot"));
		Assert.That(activity.Description, Is.EqualTo("Scanning Disk 2…"));

		// The action ending first leaves the description, and the description ending leaves nothing.
		export.Dispose();
		Assert.That(indicator.Message, Is.EqualTo("Scanning Disk 2…"));
		var read = activity.EnterBackgroundWork();
		Assert.That(indicator.Message, Is.EqualTo("Scanning Disk 2…"), "Work without a description keeps the one still running.");
		scan.Dispose();
		Assert.That(indicator.Message, Is.EqualTo("Reading Disks…"));
		read.Dispose();
		Assert.That(indicator.IsActive, Is.False);
	}

	/// <summary>Work that ends before the delay never shows, and work that lasts shows after it.</summary>
	[Test]
	public async Task OnlyWorkThatLastsShowsInTheIndicator() {
		// A hosted screen with a short delay, observed through the indicator's own notifications.
		using var provider = new ServiceCollection().BuildServiceProvider();
		using var host = new ApplicationScreenHost(provider);
		var screen = new ProbeScreen { Host = host, Title = "Drivers" };
		using var activity = new ApplicationScreenActivity(screen) { IndicatorDelay = TimeSpan.FromMilliseconds(50) };
		var indicator = host.UserInterfaceServices.LoadingIndicator;
		var shown = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
		var changes = 0;
		indicator.Changed += () => {
			changes++;
			if (indicator.IsActive)
				shown.TrySetResult(indicator.Message);
		};

		// Quick work ends unseen, even after the delay has passed.
		activity.EnterAction("Copy Name").Dispose();
		await Task.Delay(TimeSpan.FromMilliseconds(200));
		Assert.That(changes, Is.Zero);

		// Lasting work shows once the delay passes and goes when it ends.
		using (activity.EnterAction("Stop Driver")) {
			Assert.That(indicator.IsActive, Is.False, "The indicator waits for the delay.");
			Assert.That(await shown.Task.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo("Stop Driver…"));
		}
		Assert.That(indicator.IsActive, Is.False);
	}

	/// <summary>The status line shows the status text, and a running description replaces it until its work ends.</summary>
	[Test]
	public void ADescriptionReplacesTheStatusTextWhileItsWorkRuns() {
		// An unhosted screen still keeps its status line.
		var screen = new ProbeScreen { Title = "Partitions" };
		using var activity = new ApplicationScreenActivity(screen) { IndicatorDelay = TimeSpan.Zero };
		var changes = new List<string>();
		activity.Changed += () => changes.Add(activity.DisplayedStatus);

		// The status text shows, and setting the same text again is no change.
		activity.StatusText = "12 Partitions • 10:15:03 • 40 ms";
		activity.StatusText = "12 Partitions • 10:15:03 • 40 ms";
		Assert.That(activity.DisplayedStatus, Is.EqualTo("12 Partitions • 10:15:03 • 40 ms"));

		// A description replaces it while its work runs, and an action does not.
		using (activity.EnterAction("Refresh Now"))
			Assert.That(activity.DisplayedStatus, Is.EqualTo("12 Partitions • 10:15:03 • 40 ms"));
		using (activity.EnterBackgroundWork("Reading Volume Bitmap…"))
			Assert.That(activity.DisplayedStatus, Is.EqualTo("Reading Volume Bitmap…"));
		Assert.That(activity.DisplayedStatus, Is.EqualTo("12 Partitions • 10:15:03 • 40 ms"));

		// Every change was raised with its state applied.
		Assert.That(changes, Is.EqualTo(new[] {
			"12 Partitions • 10:15:03 • 40 ms", "12 Partitions • 10:15:03 • 40 ms", "12 Partitions • 10:15:03 • 40 ms", "Reading Volume Bitmap…",
			"12 Partitions • 10:15:03 • 40 ms"
		}));
	}

	/// <summary>An action that must finish keeps the screen open only while it runs, and a scope ended twice changes nothing.</summary>
	[Test]
	public void AnActionThatMustFinishBlocksClosingWhileItRuns() {
		// One blocking action among ordinary work.
		var screen = new ProbeScreen { Title = "Services" };
		using var activity = new ApplicationScreenActivity(screen) { IndicatorDelay = TimeSpan.Zero };
		var read = activity.EnterBackgroundWork();
		var stop = activity.EnterAction("Stop Service", blocksClosing: true);
		Assert.That(activity.BlocksClosing, Is.True);
		Assert.That(activity.ActionCount, Is.EqualTo(1), "Background work is not an action.");

		// Ending it twice ends it once, and the read still runs.
		stop.Dispose();
		stop.Dispose();
		Assert.That(activity.BlocksClosing, Is.False);
		Assert.That(activity.ActionCount, Is.Zero);
		Assert.That(activity.IsWorking, Is.True);
		read.Dispose();
		Assert.That(activity.IsWorking, Is.False);
	}

	/// <summary>Disposing the activity hides what it shows, and work still running never shows again.</summary>
	[Test]
	public void DisposingTheActivityHidesTheIndicator() {
		// Work showing in the indicator when the screen goes.
		using var provider = new ServiceCollection().BuildServiceProvider();
		using var host = new ApplicationScreenHost(provider);
		var screen = new ProbeScreen { Host = host, Title = "Registry" };
		var activity = new ApplicationScreenActivity(screen) { IndicatorDelay = TimeSpan.Zero };
		var indicator = host.UserInterfaceServices.LoadingIndicator;
		var search = activity.EnterBackgroundWork("Searching the Registry…");
		Assert.That(indicator.IsActive, Is.True);

		// The indicator goes, and later work is counted without showing.
		activity.Dispose();
		Assert.That(indicator.IsActive, Is.False);
		using (activity.EnterAction("Copy Key"))
			Assert.That(indicator.IsActive, Is.False);
		search.Dispose();
		Assert.That(activity.IsWorking, Is.False);
	}

	#region Inner Types

	/// <summary>A screen with a title and an optional host.</summary>
	private sealed class ProbeScreen : IApplicationScreen {
		/// <summary>The host whose loading indicator shows the screen's work.</summary>
		public IApplicationScreenHost Host { get; set; }

		/// <summary>Unused.</summary>
		public IApplicationBlock Block { get; set; }

		/// <summary>The title that names a read.</summary>
		public string Title { get; set; }
	}

	#endregion
}
