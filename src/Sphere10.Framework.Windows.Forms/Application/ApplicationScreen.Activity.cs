// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms;

// Activity and status: the commands and background work the screen runs, which the window's loading indicator shows once they last, and
// the status line that says what the screen shows. The shared ApplicationScreenActivity holds both; this part runs commands under it,
// reports their failures, keeps the screen open for a command that must finish and presents the status line on the UI thread.
public partial class ApplicationScreen {
	/// <summary>The commands and background work this screen is running and its status text, which its status line shows.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ApplicationScreenActivity Activity { get; }

	/// <summary>Whether the screen is doing something in the background: a command run through <see cref="ExecuteUiActionAsync"/>, or work
	/// declared with <see cref="EnterBackgroundWork"/>. The window's loading indicator shows it meanwhile.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool IsWorking => Activity.IsWorking;

	/// <summary>The screen's status line, a <see cref="ScreenStatusLine"/> in its designer, which shows <see cref="StatusText"/> or the
	/// description of the background work running.</summary>
	/// <remarks>The line's designer text is the screen's status until the screen sets <see cref="StatusText"/>.</remarks>
	[Browsable(true), Category("Appearance"), DefaultValue(null), Description("The screen's status line, which says what the screen shows.")]
	public ScreenStatusLine StatusLine {
		get => field;
		set {
			// The designer's text stands until the screen says otherwise.
			if (ReferenceEquals(field, value))
				return;
			field = value;
			if (value != null && Activity.StatusText == null)
				Activity.StatusText = value.Text;

			// The line shows the current status at once.
			PresentStatus();
		}
	}

	/// <summary>What the screen shows, in a sentence or a summary such as "12 Services • 10:15:03 • 40 ms", for its status line. Never an
	/// error or a hint: report errors in a dialog and disable a command until it can run.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public string StatusText {
		get => Activity.StatusText;
		protected set => Activity.StatusText = value;
	}

	/// <summary>Marks work the screen does in the background, such as a scan or a capture, until the scope is disposed. The window's loading
	/// indicator shows the description once the work lasts, and the status line shows it in place of the status text. Scopes nest. Enter
	/// it on the UI thread.</summary>
	protected IDisposable EnterBackgroundWork(string description = null) => Activity.EnterBackgroundWork(description);

	/// <summary>Runs a command the user chose. The window's loading indicator names it once it lasts, and a failure is reported through
	/// <see cref="ReportActionErrorAsync"/>, except a cancellation caused by the screen closing.</summary>
	/// <param name="action">The command's name, in Title Case, which the indicator and an error dialog show.</param>
	/// <param name="work">The command's work.</param>
	/// <param name="blocksClosing">Keeps the screen open until the command ends, for one that changes the system and must finish.</param>
	protected async Task ExecuteUiActionAsync(string action, Func<Task> work, bool blocksClosing = false) {
		// A destroyed screen runs nothing.
		Guard.ArgumentNotNullOrWhitespace(action, nameof(action));
		Guard.ArgumentNotNull(work, nameof(work));
		if (_destroyed || IsDisposed)
			return;

		// The command counts as running until its work ends, and only then is a failure reported.
		Exception error;
		using (Activity.EnterAction(action, blocksClosing))
			error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(work);
		if (error != null && !IsScreenCancellation(error))
			await ReportActionErrorAsync(action, error);
	}

	/// <summary>Tells the user that a command failed, in the application's error dialog with the error's
	/// <see cref="ExceptionExtensions.ToUserMessage"/>, and logs the error to the application's log. A screen overrides it to word the message
	/// for its product.</summary>
	protected virtual Task ReportActionErrorAsync(string action, Exception error) {
		// The full error goes to the log.
		(Block?.Parent?.Logger ?? SystemLog.Logger).Exception(error, action);

		// The user reads the message, unless the screen has gone.
		if (_destroyed || IsDisposed || Host?.UserInterfaceServices is not { } userInterface)
			return Task.CompletedTask;
		var message = error.ToUserMessage();
		return userInterface.ReportErrorAsync(action, message);
	}

	/// <summary>Whether a command's failure is the cancellation that closing the screen causes, which is not reported. A screen with its
	/// own lifetime token overrides it to recognise that token's cancellation too.</summary>
	protected virtual bool IsScreenCancellation(Exception error) => error is OperationCanceledException && (_destroyed || IsDisposed);

	/// <summary>Runs on the UI thread after the screen starts or stops work or its status changes, and shows the status in the status line.
	/// A screen overrides it to follow its work, for example to pause automatic refresh while a command that must finish runs.</summary>
	protected virtual void OnActivityChanged() => PresentStatus();

	// The activity changes on whichever thread ends its work; the screen presents it on its own, while its window exists.
	private void ActivityChanged() {
		if (_destroyed || IsDisposed)
			return;
		if (InvokeRequired)
			Tools.Exceptions.ExecuteIgnoringException(() => BeginInvoke(() => {
				if (!_destroyed && !IsDisposed)
					OnActivityChanged();
			}));
		else
			OnActivityChanged();
	}

	// Shows what the status line says now.
	private void PresentStatus() {
		if (StatusLine is { IsDisposed: false } line) {
			line.Text = Activity.DisplayedStatus ?? string.Empty;
			line.ShowActivity(Activity.Description != null);
		}
	}
}
