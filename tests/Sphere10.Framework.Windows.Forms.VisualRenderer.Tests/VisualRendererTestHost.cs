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
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using Sphere10.Framework.Web.VisualRenderer;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// What the fixtures of this project share: a message loop around a test, with a window that is kept off the desktop and never takes
/// the keyboard, the data folder the browser engine of this test process uses, and the themes that need no started framework.
/// </summary>
internal static class VisualRendererTestHost {

	/// <summary>Where a window of a test is placed, outside every display.</summary>
	public static readonly Point OffScreen = new(-20000, -20000);

	/// <summary>
	/// The data folder of the browser engine for this test process, below the temporary folder of the run. Each target framework runs in
	/// a process of its own, so none shares a browser process with another.
	/// </summary>
	public static string UserDataFolder { get; } = Path.Combine(Path.GetTempPath(), $"webview2-{Environment.ProcessId}");

	/// <summary>A folder for the files a test writes, below the temporary folder of the run.</summary>
	public static string OutputFolder { get; } = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"output-{Environment.ProcessId}")).FullName;

	/// <summary>The themes that ship with the renderer, read without a started framework.</summary>
	public static ThemeCatalog CreateThemes() => new(new BuiltInThemeProvider());

	/// <summary>Ignores the running test, saying why, on a machine without the Microsoft Edge WebView2 Runtime.</summary>
	public static void RequireEngine() {
		// The engine is a component of Windows that this project does not install
		if (!VisualRendererView.TryGetEngineVersion(out _))
			Assert.Ignore("The Microsoft Edge WebView2 Runtime is not installed on this machine, so the browser engine cannot be started.");
	}

	/// <summary>Runs a test on a message loop, with an owner window that is off the desktop, and fails it when it does not end in time.</summary>
	/// <param name="test">The test, which gets the owner window to place its controls in or to own its dialogs.</param>
	/// <param name="timeoutSeconds">How long the test may take. The engine's first start in a new data folder takes several seconds.</param>
	public static void Run(Func<Form, Task> test, int timeoutSeconds = 90) {
		// The context is left to the collector, since Windows Forms shares one marshalling control between the contexts of a thread
		Exception failure = null;
		var previousContext = SynchronizationContext.Current;
		using var restoreContext = Tools.Scope.ExecuteOnDispose(() => SynchronizationContext.SetSynchronizationContext(previousContext));
		SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());

		// A test that hangs is ended with every window it left open
		using var owner = new OwnerForm();
		using var watchdog = new System.Windows.Forms.Timer { Interval = timeoutSeconds * 1000 };
		watchdog.Tick += (_, _) => {
			failure = new AssertionException($"The test did not end within {timeoutSeconds} seconds.");
			foreach (var form in System.Windows.Forms.Application.OpenForms.Cast<Form>().Reverse().ToArray())
				form.Dispose();
			System.Windows.Forms.Application.ExitThread();
		};

		// The test runs once the owner is shown, and the owner closes when the test ends
		owner.Shown += async (_, _) => {
			using var closeOwner = Tools.Scope.ExecuteOnDispose(owner.Close);
			try {
				await test(owner);
			} catch (Exception error) {
				failure = error;
			}
		};
		watchdog.Start();
		System.Windows.Forms.Application.Run(owner);

		// The test fails, or is ignored, with what it threw
		if (failure != null)
			ExceptionDispatchInfo.Capture(failure).Throw();
	}

	/// <summary>Runs a test that needs the browser engine on a message loop, and ignores it on a machine without the engine.</summary>
	/// <param name="test">The test, which gets the owner window to place its controls in or to own its dialogs.</param>
	public static void RunWithEngine(Func<Form, Task> test) {
		// The first start of the engine in a new data folder takes several seconds, more so while four test processes start theirs
		RequireEngine();
		Run(test);
	}

	/// <summary>Waits on the message loop until a condition holds, and fails the test when it does not hold in time.</summary>
	/// <param name="condition">What the test waits for.</param>
	/// <param name="what">What the failure says was awaited.</param>
	public static async Task WaitUntilAsync(Func<bool> condition, string what) {
		// Twenty seconds in steps that let the message loop run
		for (var attempt = 0; attempt < 2000; attempt++) {
			if (condition())
				return;
			await Task.Delay(10);
		}
		throw new AssertionException($"Timed out waiting until {what}.");
	}

	/// <summary>Places an editor in the owner window, which brings it on screen, and waits until the preview it builds on arrival is done.</summary>
	/// <param name="owner">The owner window of the test.</param>
	/// <param name="editor">The editor, configured as the test needs it.</param>
	public static async Task PlaceEditorAsync(Form owner, MarkupEditorBase editor) {
		// The editor says in its status line for how long a preview is being built
		editor.Dock = DockStyle.Fill;
		owner.Controls.Add(editor);
		var status = editor.Controls.OfType<StatusStrip>().Single().Items["_previewLabel"];
		await WaitUntilAsync(() => status.Text != "Updating preview", "the editor built its first preview");
	}

	/// <summary>Finds the one control of a kind among the controls a control holds, at any depth.</summary>
	/// <param name="root">The control to look in.</param>
	public static TControl Find<TControl>(Control root)
		where TControl : Control {
		// The designer nests an editor's parts in split containers
		var pending = new Queue<Control>([root]);
		var found = new List<TControl>();
		while (pending.Count > 0)
			foreach (Control child in pending.Dequeue().Controls) {
				pending.Enqueue(child);
				if (child is TControl match)
					found.Add(match);
			}
		return found.Single();
	}

	#region Inner Types

	/// <summary>The owner window of a test: off the desktop, absent from the task bar and shown without taking the keyboard from the desktop's user.</summary>
	private sealed class OwnerForm : Form {

		/// <summary>Creates the window at the place off the desktop.</summary>
		public OwnerForm() {
			// The size gives a hosted view room to draw a page
			ShowInTaskbar = false;
			StartPosition = FormStartPosition.Manual;
			Location = OffScreen;
			ClientSize = new Size(1000, 700);
		}

		/// <summary>The window is shown without being activated.</summary>
		protected override bool ShowWithoutActivation => true;
	}

	#endregion
}
