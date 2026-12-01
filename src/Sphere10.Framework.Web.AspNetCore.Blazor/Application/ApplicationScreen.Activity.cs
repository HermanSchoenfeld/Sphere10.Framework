// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;
using Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Web.AspNetCore.Blazor;

// Activity and status: the commands and background work the screen runs, which the shell's loading indicator shows once they last, and
// the status line that says what the screen shows. The shared ApplicationScreenActivity holds both, as it does for a WinForms screen;
// this part runs commands under it, reports their failures through the circuit's UI services, keeps the screen from closing while a
// command that must finish runs, and renders the screen and its status line on the renderer when the activity changes.
public abstract partial class ApplicationScreen {
	// Raised when the activity changes, so a status line placed in the screen follows it without a render of the screen.
	internal event EventHandlerEx ActivityChanged;

	// Whether the screen was working when its activity was last presented.
	private bool _presentedWorking;

	/// <summary>The commands and background work this screen is running and its status text, which its
	/// <see cref="UI.Controls.ScreenStatusLine"/> shows.</summary>
	public ApplicationScreenActivity Activity { get; }

	/// <summary>Whether the screen is doing something in the background: a command run through <see cref="ExecuteUiActionAsync"/>, or work
	/// declared with <see cref="EnterBackgroundWork"/>. The shell's loading indicator shows it meanwhile.</summary>
	public bool IsWorking => Activity.IsWorking;

	/// <summary>What the screen shows, in a sentence or a summary such as "12 Licences • 10:15:03", for its status line. Never an error or
	/// a hint: report errors in a dialog and disable a command until it can run.</summary>
	public string StatusText {
		get => Activity.StatusText;
		protected set => Activity.StatusText = value;
	}

	/// <summary>Marks work the screen does in the background, such as a search or an import, until the scope is disposed. The shell's
	/// loading indicator shows the description once the work lasts, and the status line shows it in place of the status text. Scopes
	/// nest. Enter it on the renderer's context.</summary>
	protected IDisposable EnterBackgroundWork(string description = null) => Activity.EnterBackgroundWork(description);

	/// <summary>Runs a command the user chose. The shell's loading indicator names it once it lasts, and a failure is reported through
	/// <see cref="ReportActionErrorAsync"/>, except a cancellation caused by the screen closing.</summary>
	/// <param name="action">The command's name, in Title Case, which the indicator and an error dialog show.</param>
	/// <param name="work">The command's work.</param>
	/// <param name="blocksClosing">Keeps the screen open until the command ends, for one that changes records and must finish.</param>
	protected async Task ExecuteUiActionAsync(string action, Func<Task> work, bool blocksClosing = false) {
		// A disposed screen runs nothing.
		Guard.ArgumentNotNullOrWhitespace(action, nameof(action));
		Guard.ArgumentNotNull(work, nameof(work));
		if (_disposed)
			return;

		// The command counts as running until its work ends, and only then is a failure reported.
		Exception error;
		using (Activity.EnterAction(action, blocksClosing))
			error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(work);
		if (error != null && !IsScreenCancellation(error))
			await ReportActionErrorAsync(action, error);
	}

	/// <summary>Tells the user that a command failed, in the circuit's error dialog with the error's message, and logs the error. A screen
	/// overrides it to word the message for its product.</summary>
	protected virtual Task ReportActionErrorAsync(string action, Exception error) {
		// The full error goes to the log.
		((Block ?? Session?.Block)?.Parent?.Logger ?? SystemLog.Logger).Exception(error, action);

		// The user reads the message, unless the screen has gone.
		if (_disposed || UserInterfaceServices == null)
			return Task.CompletedTask;
		var message = (error is AggregateException { InnerExceptions.Count: 1 } aggregate ? aggregate.InnerExceptions[0] : error).Message;
		return UserInterfaceServices.ReportErrorAsync(action, message);
	}

	/// <summary>Whether a command's failure is the cancellation that disposing the screen causes, which is not reported. A screen with its
	/// own lifetime token overrides it to recognise that token's cancellation too.</summary>
	protected virtual bool IsScreenCancellation(Exception error) => error is OperationCanceledException && _disposed;

	/// <summary>Runs on the renderer's context after the screen starts or stops work or its status changes, before the screen renders
	/// again. A screen overrides it to follow its work.</summary>
	protected virtual void OnActivityChanged() {
	}

	// The activity changes on whichever thread ends its work; a rendered screen follows it on the renderer, and its status line follows it
	// even when the screen is not rendered by a renderer.
	private void PresentActivity() {
		if (_disposed)
			return;
		ActivityChanged?.Invoke();
		if (_initialized)
			_ = InvokeAsync(() => {
				// The screen follows its work before it renders.
				if (_disposed)
					return;
				OnActivityChanged();

				// Commands may follow the work, and the shell may read them while it lasts. The renders that start and end it can both be
				// acknowledged after it has ended, so each change publishes them again.
				if (_presentedWorking != IsWorking) {
					_presentedWorking = IsWorking;
					_publishedPresentation = null;
				}
				StateHasChanged();
			});
	}
}
