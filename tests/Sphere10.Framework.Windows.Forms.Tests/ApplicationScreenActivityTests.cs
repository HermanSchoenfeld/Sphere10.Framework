// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using Sphere10.Framework.Application;
using Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>A native screen's activity and commands: its status line, the window's loading indicator while a command or background work
/// runs, failure reporting, the close veto of a command that must finish, and the menus that mirror its toolbar.</summary>
[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class ApplicationScreenActivityTests {
	private bool _startedFramework;

	/// <summary>Starts the framework the main window needs, unless another fixture did.</summary>
	[OneTimeSetUp]
	public void StartFramework() {
		_startedFramework = !Sphere10Framework.Instance.IsStarted;
		if (_startedFramework)
			Sphere10Framework.Instance.Build().StartFramework();
	}

	/// <summary>Ends the framework this fixture started.</summary>
	[OneTimeTearDown]
	public void EndFramework() {
		if (_startedFramework)
			Sphere10Framework.Instance.EndFramework();
	}

	/// <summary>The status line keeps its designer text until the screen sets its status, and a running description replaces the status.</summary>
	[Test]
	public void TheStatusLineShowsTheStatusTextAndTheRunningDescription() {
		// A screen whose designer gave its status line a first text.
		using var screen = new ProbeScreen();
		Assert.That(screen.StatusLine.Text, Is.EqualTo("Open this tool to read it."));
		Assert.That(screen.StatusText, Is.EqualTo("Open this tool to read it."));

		// The status shows, a description replaces it while its work runs, and the status returns.
		screen.ShowStatus("12 Services • 10:15:03 • 40 ms");
		Assert.That(screen.StatusLine.Text, Is.EqualTo("12 Services • 10:15:03 • 40 ms"));
		var height = screen.StatusLine.Height;
		var spinner = (LoadingCircle)screen.StatusLine.Controls[0];
		using (screen.Scan("Scanning Services…")) {
			Assert.That(spinner.Active, Is.True);
			Assert.That(screen.StatusLine.Height, Is.EqualTo(height));
			Assert.That(screen.StatusLine.Text, Is.EqualTo("Scanning Services…"));
			Assert.That(screen.IsWorking, Is.True);
		}
		Assert.That(screen.StatusLine.Text, Is.EqualTo("12 Services • 10:15:03 • 40 ms"));
		Assert.That(screen.IsWorking, Is.False);
	}

	/// <summary>Work that ends on a worker updates the status line on the screen's own thread.</summary>
	[Test]
	public async Task WorkEndingOnAWorkerUpdatesTheStatusLineOnTheUIThread() {
		// A screen with a window handle, so a worker's change can be posted to it.
		using var screen = new ProbeScreen();
		_ = screen.Handle;
		screen.ShowStatus("3 Drivers");
		var scan = screen.Scan("Reading Driver Files…");
		var uiThread = Environment.CurrentManagedThreadId;

		// Ending the work on a worker reaches the status line through the screen's message queue.
		await Task.Run(scan.Dispose);
		for (var waited = 0; screen.StatusLine.Text != "3 Drivers" && waited < 5000; waited += 10) {
			System.Windows.Forms.Application.DoEvents();
			await Task.Delay(10);
		}
		Assert.That(screen.StatusLine.Text, Is.EqualTo("3 Drivers"));
		Assert.That(screen.ActivityThreads, Is.All.EqualTo(uiThread));
	}

	/// <summary>A hosted screen's command shows in the window's loading indicator while it runs, and its failure is reported once it ends.</summary>
	[Test]
	public async Task ACommandShowsInTheLoadingIndicatorAndItsFailureIsReported() {
		// A hosted screen whose activity shows work at once.
		using var form = CreateForm(out var block);
		using var ownedBlock = block;
		var screen = (ProbeScreen)await form.ScreenHost.ActivateScreenAsync(block, typeof(ProbeScreen));
		screen.Activity.IndicatorDelay = TimeSpan.Zero;

		// The command names itself in the indicator while it runs.
		string shown = null;
		await screen.RunAsync("Stop Driver", () => {
			shown = form.LoadingIndicator.Message;
			throw new InvalidOperationException("The driver is in use.");
		});
		Assert.That(shown, Is.EqualTo("Stop Driver…"));

		// The failure was reported once the command had ended, under the command's name.
		Assert.That(form.LoadingIndicator.IsActive, Is.False);
		Assert.That(screen.Reported, Is.EqualTo(new[] { ("Stop Driver", "The driver is in use.", false) }));
	}

	/// <summary>A command that must finish keeps the screen open until it ends.</summary>
	[Test]
	public async Task ACommandThatMustFinishKeepsTheScreenOpen() {
		// A hosted screen running a command that must finish.
		using var form = CreateForm(out var block);
		using var ownedBlock = block;
		var screen = (ProbeScreen)await form.ScreenHost.ActivateScreenAsync(block, typeof(ProbeScreen));
		var release = new TaskCompletionSource();
		var command = screen.RunAsync("Restore Backup", () => release.Task, blocksClosing: true);

		// Closing is refused while it runs and allowed once it ends.
		Assert.That(await form.ScreenHost.CloseScreenAsync(screen), Is.False);
		release.SetResult();
		await command;
		Assert.That(await form.ScreenHost.CloseScreenAsync(screen), Is.True);
	}

	/// <summary>The cancellation that closing the screen causes is not reported, and a destroyed screen runs no command.</summary>
	[Test]
	public async Task ACancellationCausedByClosingTheScreenIsNotReported() {
		// A command waiting when the screen goes.
		var screen = new ProbeScreen();
		var release = new TaskCompletionSource();
		var command = screen.RunAsync("Search Registry", async () => {
			await release.Task;
			throw new OperationCanceledException();
		});
		screen.Dispose();

		// Its cancellation ends quietly, and a later command does not run.
		release.SetResult();
		await command;
		var ran = false;
		await screen.RunAsync("Copy Key", () => {
			ran = true;
			return Task.CompletedTask;
		});
		Assert.That(screen.Reported, Is.Empty);
		Assert.That(ran, Is.False);
	}

	/// <summary>The menus mirror the toolbar: placed commands under File and View, the rest under the screen's own menu, in toolbar order.</summary>
	[Test]
	public void CommandMenusMirrorTheToolBar() {
		// A screen whose toolbar holds commands for File, View and its own menu.
		using var screen = new ProbeScreen();
		_ = screen.Menus;
		var menus = screen.ScreenMenuStrip.Items.OfType<ToolStripCommandMenu>().ToArray();
		Assert.That(menus.Select(menu => menu.Text), Is.EqualTo(new[] { "File", "View", "Probe" }));
		Assert.That(menus.Select(menu => menu.MergeAction), Is.EqualTo(new[] { MergeAction.Append, MergeAction.Insert, MergeAction.Insert }));

		// Each menu offers its commands, and an entry clicks the toolbar command it mirrors.
		string[] Entries(ToolStripCommandMenu menu) {
			menu.RefreshCommands();
			return menu.DropDownItems.Cast<ToolStripItem>().Select(entry => entry is ToolStripSeparator ? "-" : entry.Text).ToArray();
		}
		Assert.That(Entries(menus[0]), Is.EqualTo(new[] { "Export…" }));
		Assert.That(Entries(menus[1]), Is.EqualTo(new[] { "Refresh Now" }));
		Assert.That(Entries(menus[2]), Is.EqualTo(new[] { "Inspect", "-", "Copy Name" }), "A label is left out and a separator stays.");
		menus[2].DropDownItems.Cast<ToolStripItem>().First().PerformClick();
		Assert.That(screen.Clicked, Is.EqualTo(new[] { "Inspect" }));

		// A command kept off the toolbar's face is still in its menu.
		Assert.That(screen.ScreenToolBar.Items["copy"].Overflow, Is.EqualTo(ToolStripItemOverflow.Always));
	}

	/// <summary>An ampersand in a screen's title is shown in the name of its own menu, where a single one would be read as an access key.</summary>
	[Test]
	public void AnAmpersandInTheTitleIsShownInTheMenuName() {
		// A screen whose title holds an ampersand.
		using var screen = new ProbeScreen { Title = "Files & Folders" };
		_ = screen.Menus;

		// A menu shows a doubled ampersand as one.
		var menus = screen.ScreenMenuStrip.Items.OfType<ToolStripCommandMenu>().ToArray();
		Assert.That(menus.Select(menu => menu.Text), Is.EqualTo(new[] { "File", "View", "Files && Folders" }));
	}

	/// <summary>A running window starts with no status, where it used to show the placeholder text of its designer.</summary>
	[Test]
	public void ARunningWindowStartsWithoutTheDesignersStatusText() {
		// A main window as an application creates it.
		using var form = CreateForm(out _);

		// Nothing is shown until the application sets a status.
		Assert.That(form.Status, Is.Empty);
	}

	// A main window off screen with the probe screen's block registered.
	private static BlockMainForm CreateForm(out ApplicationBlock block) {
		var form = new BlockMainForm {
			ScreenMode = ScreenMode.MultiView, StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000), Size = new Size(800, 600), ShowInTaskbar = false
		};
		block = new ApplicationBlockBuilder()
			.WithName("Activity")
			.AddScreen<ProbeScreen>(screen => screen.WithTitle("Probe").WithActivationMode(ScreenActivationMode.SingleInstance))
			.WithDefaultScreen<ProbeScreen>()
			.Build();
		form.RegisterBlock(block);
		// A window handle lets a worker's change be posted to the form; showing it is not needed, and would run the application's load events.
		_ = form.Handle;
		return form;
	}

	#region Inner Types

	/// <summary>A screen with a status line and a toolbar whose commands its menus mirror, which records its reports and threads.</summary>
	public sealed class ProbeScreen : ApplicationScreen {
		/// <summary>Builds the status line and toolbar a designer would, and places the toolbar's commands in its menus.</summary>
		public ProbeScreen() {
			// The status line and the toolbar.
			Title = "Probe";
			StatusLine = new ScreenStatusLine { Text = "Open this tool to read it." };
			Controls.Add(StatusLine);
			var export = Button("export", "Export…");
			var refresh = Button("refresh", "Refresh Now");
			var inspect = Button("inspect", "Inspect");
			var copy = Button("copy", "Copy Name");
			var toolBar = new ToolStrip();
			toolBar.Items.AddRange(new ToolStripItem[] { export, refresh, inspect, new ToolStripSeparator(), new ToolStripLabel("Filter:"), copy });
			Controls.Add(toolBar);
			ScreenToolBar = toolBar;

			// The menus mirror the toolbar.
			UseCommandMenus();
			AssignCommandMenu(ScreenCommandMenus.File, export);
			AssignCommandMenu(ScreenCommandMenus.View, refresh);
			OfferFromMenus(copy);
		}

		/// <summary>The failures reported, with whether the screen had been destroyed.</summary>
		public List<(string Action, string Message, bool Destroyed)> Reported { get; } = new();

		/// <summary>The commands clicked.</summary>
		public List<string> Clicked { get; } = new();

		/// <summary>The threads the activity changes were presented on.</summary>
		public List<int> ActivityThreads { get; } = new();

		/// <summary>Sets the status text.</summary>
		public void ShowStatus(string text) => StatusText = text;

		/// <summary>Enters background work.</summary>
		public IDisposable Scan(string description) => EnterBackgroundWork(description);

		/// <summary>Runs a command.</summary>
		public Task RunAsync(string action, Func<Task> work, bool blocksClosing = false) => ExecuteUiActionAsync(action, work, blocksClosing);

		/// <summary>Records the failure instead of showing a dialog.</summary>
		protected override Task ReportActionErrorAsync(string action, Exception error) {
			Reported.Add((action, error.Message, IsDisposed));
			return Task.CompletedTask;
		}

		/// <summary>Records the thread, then presents the status.</summary>
		protected override void OnActivityChanged() {
			ActivityThreads.Add(Environment.CurrentManagedThreadId);
			base.OnActivityChanged();
		}

		// A toolbar button that records its clicks.
		private ToolStripButton Button(string name, string text) {
			var button = new ToolStripButton(text) { Name = name };
			button.Click += (_, _) => Clicked.Add(text);
			return button;
		}
	}

	#endregion
}
