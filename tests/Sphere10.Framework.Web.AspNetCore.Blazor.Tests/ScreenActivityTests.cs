// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using Sphere10.Framework.Application;
using Sphere10.Framework.Web.AspNetCore.Blazor.UI.Application;
using Sphere10.Framework.Web.AspNetCore.Blazor.UI.Controls;
using SharedUI = global::Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Web.AspNetCore.Blazor.Tests;

/// <summary>A Blazor screen's activity, as a WinForms screen's: its status line, failure reporting, the leave veto of a command that must
/// finish, and the shell's loading indicator that shows lasting work.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ScreenActivityTests {

	/// <summary>The status line shows the screen's status text and the description of its running work, and follows each change.</summary>
	[Test]
	public async Task TheStatusLineShowsTheStatusTextAndTheRunningDescription() {
		// A screen with a status, and its status line.
		var screen = new ActivityScreen();
		screen.ShowStatus("12 Licences • 10:15:03");
		await RenderAsync<ScreenStatusLine>(new() { [nameof(ScreenStatusLine.Screen)] = screen }, markup => {
			// The status shows, a description replaces it while its work runs, and the status returns.
			Assert.That(markup(), Does.Match("<div[^>]*role=\"status\"[^>]*>12 Licences • 10:15:03</div>"));
			using (screen.Scan("Importing Orders…"))
				Assert.That(markup(), Does.Contain(">Importing Orders…</div>"));
			Assert.That(markup(), Does.Contain(">12 Licences • 10:15:03</div>"));
			return Task.CompletedTask;
		});
	}

	/// <summary>A command's failure is reported once it has ended, and a cancellation caused by disposing the screen is not.</summary>
	[Test]
	public async Task ACommandsFailureIsReportedOnceItEnds() {
		// A failing command.
		var screen = new ActivityScreen();
		bool? workingDuringCommand = null;
		await screen.RunAsync("Issue Licence", () => {
			workingDuringCommand = screen.IsWorking;
			throw new InvalidOperationException("The product is locked.");
		});
		Assert.That(workingDuringCommand, Is.True);
		Assert.That(screen.Reported, Is.EqualTo(new[] { ("Issue Licence", "The product is locked.", true) }), "It was reported after it ended.");

		// A command cancelled by the screen's disposal ends quietly, and a disposed screen runs nothing.
		var release = new TaskCompletionSource();
		var cancelled = screen.RunAsync("Search Orders", async () => {
			await release.Task;
			throw new OperationCanceledException();
		});
		await screen.DisposeAsync();
		release.SetResult();
		await cancelled;
		var ran = false;
		await screen.RunAsync("Copy Key", () => {
			ran = true;
			return Task.CompletedTask;
		});
		Assert.That(screen.Reported, Has.Count.EqualTo(1));
		Assert.That(ran, Is.False);
	}

	/// <summary>The default report shows the command's name and the error's message in the circuit's error dialog.</summary>
	[Test]
	public async Task TheDefaultReportUsesTheCircuitsErrorDialog() {
		// A screen whose UI services record their reports.
		await using var provider = new ServiceCollection().BuildServiceProvider();
		using var host = new SharedUI.ApplicationScreenHost(provider);
		using var services = new RecordingServices(host, provider);
		var screen = new DefaultReportScreen { UserInterfaceServices = services };

		// A wrapped failure reports its own message.
		await screen.RunAsync("Revoke Licence", () => Task.FromException(new AggregateException(new InvalidOperationException("Already revoked."))));
		Assert.That(services.Errors, Is.EqualTo(new[] { ("Revoke Licence", "Already revoked.") }));
	}

	/// <summary>Reports made while another is shown wait for it, because the modal host shows one dialog at a time.</summary>
	[Test]
	public async Task ReportsAreShownOneAfterAnother() {
		// UI services whose reports stay open until they are closed.
		await using var provider = new ServiceCollection().BuildServiceProvider();
		using var host = new ApplicationScreenHost(provider);
		using var services = new OpenReportServices(host, provider);

		// Two failures reported at once show the first only.
		var first = services.ReportErrorAsync("Read Orders", "The database is locked.");
		var second = services.ReportErrorAsync("Read Order", "The database is locked.");
		Assert.That(services.Open, Has.Count.EqualTo(1));
		Assert.That(second.IsCompleted, Is.False);

		// Closing the first shows the second.
		services.Open[0].SetResult();
		await first;
		Assert.That(() => services.Open.Count, Is.EqualTo(2).After(5000, 10));
		services.Open[1].SetResult();
		await second;
	}

	/// <summary>A command that must finish keeps the screen from being left until it ends.</summary>
	[Test]
	public async Task ACommandThatMustFinishKeepsTheScreenOpen() {
		// A command that must finish, waiting.
		var screen = new ActivityScreen();
		var release = new TaskCompletionSource();
		var command = screen.RunAsync("Refund Order", () => release.Task, blocksClosing: true);

		// Leaving is refused while it runs and allowed once it ends.
		Assert.That(await ((SharedUI.IApplicationScreen)screen).CanDeactivateAsync(CancellationToken.None), Is.False);
		release.SetResult();
		await command;
		Assert.That(await ((SharedUI.IApplicationScreen)screen).CanDeactivateAsync(CancellationToken.None), Is.True);
	}

	/// <summary>The shell's loading indicator shows its message while it is on and nothing while the application is idle.</summary>
	[Test]
	public async Task TheShellsLoadingIndicatorShowsTheMessageWhileItIsOn() {
		// An idle indicator renders nothing.
		var indicator = new LoadingIndicator();
		await RenderAsync<ApplicationLoadingIndicator>(new() { [nameof(ApplicationLoadingIndicator.Indicator)] = indicator }, markup => {
			Assert.That(markup().Trim(), Is.Empty);

			// Work shows its message, and the indicator goes when it ends.
			using (indicator.Show("Reading Licences…"))
				Assert.That(markup(), Does.Match("role=\"status\"[^>]*>[\\s\\S]*>Reading Licences…</span>"));
			Assert.That(markup().Trim(), Is.Empty);
			return Task.CompletedTask;
		});
	}

	// Renders a component on its renderer's dispatcher and runs the assertions there, which read its current markup with entities decoded.
	private static async Task RenderAsync<TComponent>(Dictionary<string, object> parameters, Func<Func<string>, Task> assertions)
		where TComponent : IComponent {
		await using var provider = new ServiceCollection().AddLogging().BuildServiceProvider();
		await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
		await renderer.Dispatcher.InvokeAsync(async () => {
			var rendered = await renderer.RenderComponentAsync<TComponent>(ParameterView.FromDictionary(parameters));
			await rendered.QuiescenceTask;
			await assertions(() => WebUtility.HtmlDecode(rendered.ToHtmlString()));
		});
	}

	#region Inner Types

	/// <summary>A screen that exposes its activity members and records the failures reported.</summary>
	private sealed class ActivityScreen : ApplicationScreen {
		/// <summary>The failures reported, with whether the screen had stopped working by then.</summary>
		public List<(string Action, string Message, bool Ended)> Reported { get; } = new();

		/// <summary>Sets the status text.</summary>
		public void ShowStatus(string text) => StatusText = text;

		/// <summary>Enters background work.</summary>
		public IDisposable Scan(string description) => EnterBackgroundWork(description);

		/// <summary>Runs a command.</summary>
		public Task RunAsync(string action, Func<Task> work, bool blocksClosing = false) => ExecuteUiActionAsync(action, work, blocksClosing);

		/// <summary>Records the failure instead of showing a dialog.</summary>
		protected override Task ReportActionErrorAsync(string action, Exception error) {
			Reported.Add((action, error.Message, !IsWorking));
			return Task.CompletedTask;
		}
	}

	/// <summary>A screen that reports failures through the base's default.</summary>
	private sealed class DefaultReportScreen : ApplicationScreen {
		/// <summary>Runs a command.</summary>
		public Task RunAsync(string action, Func<Task> work) => ExecuteUiActionAsync(action, work);
	}

	/// <summary>UI services whose dialogs stay open until the test closes them.</summary>
	private sealed class OpenReportServices(IApplicationScreenHost host, IServiceProvider provider) : BlazorUserInterfaceServices(host, provider) {
		/// <summary>The dialogs shown so far, in order.</summary>
		public List<TaskCompletionSource> Open { get; } = new();

		/// <summary>Opens a dialog that ends when the test closes it.</summary>
		public override Task ExecuteInUIFriendlyContextAsync(Func<Task> action, CancellationToken cancellationToken = default) {
			var dialog = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			Open.Add(dialog);
			return dialog.Task;
		}
	}

	/// <summary>UI services that record the errors reported instead of showing them.</summary>
	private sealed class RecordingServices(SharedUI.IApplicationScreenHost host, IServiceProvider provider) : ApplicationUserInterfaceServices(host, provider) {
		/// <summary>The errors reported, by title and message.</summary>
		public List<(string Title, string Message)> Errors { get; } = new();

		/// <summary>Records the error.</summary>
		public override Task ReportErrorAsync(string title, string message, CancellationToken cancellationToken = default) {
			Errors.Add((title, message));
			return Task.CompletedTask;
		}
	}

	#endregion
}
