// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

[assembly: Sphere10.Framework.Windows.Forms.VisualRenderer.Tests.NoUiExceptionDialogs]

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// Keeps the Windows Forms "Unhandled exception has occurred in a component" dialog off the desktop while the tests run. Before each
/// test it routes exceptions that escape a UI thread's message loop to a handler that records them, and after the test it fails that test
/// with what was recorded.
/// </summary>
/// <remarks>Windows Forms keeps one thread exception handler for each thread, so a test that installs its own replaces this one for its
/// duration, and the handler is installed again before the next test. A test that runs windows on a thread of its own calls
/// <see cref="GuardThisThread"/> first on that thread.</remarks>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class NoUiExceptionDialogsAttribute : Attribute, ITestAction {
	private static readonly SynchronizedQueue<Exception> Unhandled = new();

	// On a thread this attribute does not guard, Windows Forms throws the exception where it shows the dialog otherwise. It reads the
	// switch once, when the first exception escapes, so the switch is set before any test runs.
	static NoUiExceptionDialogsAttribute() => AppContext.SetSwitch("System.Windows.Forms.DoNotCatchUnhandledExceptions", true);

	/// <summary>Runs around every test.</summary>
	public ActionTargets Targets => ActionTargets.Test;

	/// <summary>Records the exceptions that escape the calling thread's message handling, for the running test to fail with, instead of
	/// letting Windows Forms show its dialog. Call it on a thread a test starts before the thread creates a window.</summary>
	public static void GuardThisThread() {
		// Subscribing twice would record every exception twice
		System.Windows.Forms.Application.ThreadException -= Record;
		System.Windows.Forms.Application.ThreadException += Record;
	}

	/// <summary>Forgets earlier exceptions and guards the test's thread.</summary>
	public void BeforeTest(ITest test) {
		// What an earlier test left behind is not this test's
		Unhandled.Clear();
		GuardThisThread();
	}

	/// <summary>Fails the test with the first exception a UI thread raised during it.</summary>
	public void AfterTest(ITest test) {
		// The first exception is taken under the queue's scope and reported after it
		Exception error = null;
		using (Unhandled.EnterWriteScope())
			if (Unhandled.Count > 0)
				error = Unhandled.Dequeue();
		if (error != null)
			Assert.Fail($"A UI thread raised an unhandled exception during the test, which Windows Forms would have shown in a dialog: {error}");
	}

	// Records the exception instead of letting Windows Forms show its dialog.
	private static void Record(object sender, ThreadExceptionEventArgs args) => Unhandled.Enqueue(args.Exception);
}
