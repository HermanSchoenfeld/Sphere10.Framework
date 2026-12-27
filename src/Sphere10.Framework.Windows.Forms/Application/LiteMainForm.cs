// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Application;
using Sphere10.Framework.Application.UI;
using Microsoft.Extensions.DependencyInjection;
using SharedUI = global::Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms;

public partial class LiteMainForm : ApplicationForm, IMainForm {
	public event EventHandler FirstActivation;
	public event EventHandler FirstTimeExecutedBySystemEvent;
	public event EventHandler NotFirstTimeExecutedBySystemEvent;
	public event EventHandler FirstTimeExecutedByUserEvent;
	public event EventHandler NotFirstTimeExecutedByUserEvent;
	public event EventHandler<CancelEventArgs> ApplicationExitingEvent;

	private bool _confirmingExit;
	private bool _applicationExiting;
	private bool _exitConfirmed;
	private bool _forceExitConfirmed;
	private bool _runningShutdown;
	private bool _finalClose;
	private bool _nativeCloseApproved;
	private Func<Task> _approvedShutdownAsync;
	private TaskCompletionSource<ApplicationCloseResult> _approvedCloseCompletion;
	private SynchronizationContext _approvedCloseContext;
	private FormCloseAction? _closeActionBeforeExit;
	private CancellationToken _exitConfirmationCancellationToken;
	private bool _displayingNotice;

	public LiteMainForm() {
		System.Windows.Forms.Application.ThreadException += ApplicationOnThreadException;
		InitializeComponent();
		FirstActivationRaised = false;
		NumberActivations = 0;
	}

	/// <summary>Whether the window exits without asking "Are you sure you want to exit?". That question alone is skipped: the exit
	/// guards still run, so a screen with unsaved changes still asks its close question and can keep the window open. Only a forced
	/// exit (<c>Exit(force: true)</c>, <c>Application.ExitAsync(true)</c>) or a session that is ending closes the window without any
	/// question.</summary>
	protected bool SuppressExitConfirmation { get; set; }

	protected bool ScreenExitPermissionsChecked { get; private set; }

	internal SharedUI.IApplication Application { get; set; }

	// The runner lends its actual service provider; forms never create or dispose another container.
	internal IServiceProvider ApplicationServices { get; private set; }

	/// <summary>Opens the running application's settings, preferring the active screen unless an owner is supplied.</summary>
	public Task<DialogResult> ShowScreenOptionsAsync(object selectedOwner = null, CancellationToken cancellationToken = default)
		=> ShowScreenOptionsAsync(selectedOwner, this, cancellationToken);

	internal void AttachApplicationServices(IServiceProvider services) {
		Guard.Ensure(ApplicationServices == null || ReferenceEquals(ApplicationServices, services), "The main form already belongs to another application provider.");
		ApplicationServices = services;
	}

	// The invoking window selects its own active settings and owns the modal presentation.
	internal Task<DialogResult> ShowScreenOptionsFromAsync(IUserInterfaceServices userInterface, CancellationToken cancellationToken = default) {
		var screen = userInterface.ScreenHost?.ActiveScreen;
		var selectedOwner = screen?.ScreenSettings ?? screen?.Block?.BlockSettings ?? screen?.Block?.Source?.PluginSettings;
		var owner = (screen as Control)?.FindForm() ?? this;
		return ShowScreenOptionsAsync(selectedOwner, owner, cancellationToken);
	}

	// Keep the existing dialog's actual owner graph and provider while choosing the calling native window.
	private async Task<DialogResult> ShowScreenOptionsAsync(object selectedOwner, IWin32Window owner, CancellationToken cancellationToken) {
		cancellationToken.ThrowIfCancellationRequested();
		using var dialog = CreateScreenOptionsDialog(selectedOwner);
		return await dialog.ShowDialogAsync(owner);
	}

	/// <summary>Lets an application configure the Options dialog's policies before the existing host shows it.</summary>
	protected virtual ApplicationSettingsDialog CreateScreenOptionsDialog(object selectedOwner)
		=> new ApplicationSettingsDialog(Application as IApplication, ApplicationServices, selectedOwner);

	#region Form Methods



	internal async Task<bool> ConfirmApplicationExitAsync(CancellationToken cancellationToken) {
		cancellationToken.ThrowIfCancellationRequested();
		// A window that suppresses the confirmation answers yes, and the application's exit guards run as for any other exit
		if (SuppressExitConfirmation)
			return true;
		var previousToken = _exitConfirmationCancellationToken;
		_exitConfirmationCancellationToken = cancellationToken;
		using var restoreToken = Tools.Scope.ExecuteOnDispose(() => _exitConfirmationCancellationToken = previousToken);
		return await ConfirmExitAsync().WaitAsync(cancellationToken);
	}

	internal bool CanApplicationExit() {
		var previouslyChecked = ScreenExitPermissionsChecked;
		ScreenExitPermissionsChecked = true;
		using var restorePermissions = Tools.Scope.ExecuteOnDispose(() => ScreenExitPermissionsChecked = previouslyChecked);
		var cancellation = new CancelEventArgs();
		FireApplicationExitingEvent(cancellation);
		return !cancellation.Cancel;
	}


	internal async Task<ApplicationCloseResult> CloseFromApplicationAsync(bool force, Func<Task> shutdown) {
		if (IsDisposed)
			return new ApplicationCloseResult(true, null);
		Guard.ArgumentNotNull(shutdown, nameof(shutdown));
		// Continuations must complete before the final native close can end its message loop.
		var completion = new TaskCompletionSource<ApplicationCloseResult>();
		_approvedCloseCompletion = completion;
		_approvedCloseContext = SynchronizationContext.Current;
		_approvedShutdownAsync = shutdown;
		_exitConfirmed = true;
		_forceExitConfirmed = force;
		ApplicationExiting = true;
		_closeActionBeforeExit ??= CloseAction;
		CloseAction = FormCloseAction.Close;
		using var restoreExit = Tools.Scope.ExecuteOnDispose(() => {
			_approvedShutdownAsync = null;
			_approvedCloseCompletion = null;
			_approvedCloseContext = null;
			_forceExitConfirmed = false;
			if (!IsDisposed) {
				_exitConfirmed = false;
				ApplicationExiting = false;
				RestoreCloseAction();
			}
		});
		Close();
		return await completion.Task;
	}

	protected virtual void OnFirstActivated() {
	}

	protected override async void OnDpiChanged(DpiChangedEventArgs e) {
		base.OnDpiChanged(e);
		if (_displayingNotice || e.DeviceDpiOld == e.DeviceDpiNew || ApplicationExiting
			|| Disposing || IsDisposed || DesignMode || Tools.Runtime.IsDesignMode
			|| !Screen.FromHandle(Handle).Primary
			|| !WinAPI.USER32.AreDpiAwarenessContextsEqual(WinAPI.USER32.GetWindowDpiAwarenessContext(Handle), new IntPtr((int)DpiAwarenessContext.SystemAware)))
			return;
		_displayingNotice = true;
		try {
			await ReportInfoAsync("Display scaling changed",
				"Your main display's scaling has changed. This application may now look blurry or differently sized. "
				+ "To restore sharp text and controls, save your work, sign out of Windows, sign back in, and reopen the application.");
		} finally {
			_displayingNotice = false;
		}
	}

	// Shown every time window becomes active window
	protected override void OnActivated(EventArgs e) {
		NumberActivations++;
		base.OnActivated(e);
		if (!FirstActivationRaised) {
			FirstActivationRaised = true;
			if (!ApplicationExiting)
				FireFirstActivatedEvent();
		}
	}

	protected override void OnLoad(EventArgs e) {
		base.OnLoad(e);
		if (!DesignMode && !Tools.Runtime.IsDesignMode) {

			//// initialize local members

			#region Fire First Time Use Events

			// Only an application that tracks its usage (UseUsageTracking) knows whether this is its first start, so no event fires in another.
			var usageInfo = Sphere10Framework.Instance.ServiceProvider.GetService<IProductUsageServices>()?.ProductUsageInformation;
			if (usageInfo != null) {
				if (usageInfo.NumberOfUsesBySystem == 1)
					FireFirstTimeExecutedBySystemEvent();
				else
					FireNotFirstTimeExecutedBySystemEvent();

				// The user's first start is counted apart from the machine's.
				if (usageInfo.NumberOfUsesByUser == 1)
					FireFirstTimeExecutedByUserEvent();
				else
					FireNotFirstTimeExecutedByUserEvent();
			}

			#endregion

		}
	}

	protected sealed override async void OnFormClosing(FormClosingEventArgs Args) {
		// Native observers approved this close before asynchronous shutdown started.
		if (_finalClose)
			return;
		if (_runningShutdown) {
			Args.Cancel = true;
			return;
		}
		if (Application != null && _confirmingExit && !_exitConfirmed) {
			Args.Cancel = true;
			return;
		}
		if (_exitConfirmed && _nativeCloseApproved)
			_nativeCloseApproved = false;
		else
			base.OnFormClosing(Args);
		if (_forceExitConfirmed)
			Args.Cancel = false;
		if (Args.Cancel) {
			ApplicationExiting = false;
			RestoreCloseAction();
			_approvedCloseCompletion?.TrySetResult(new ApplicationCloseResult(false, null));
			return;
		}
		if (_exitConfirmed) {
			var shutdown = _approvedShutdownAsync;
			if (shutdown == null)
				return;
			Args.Cancel = true;
			_approvedShutdownAsync = null;
			var completion = _approvedCloseCompletion;
			var closeContext = _approvedCloseContext;
			_runningShutdown = true;
			var previouslyEnabled = Enabled;
			using var restoreShutdown = Tools.Scope.ExecuteOnDispose(() => {
				if (!IsDisposed)
					Enabled = previouslyEnabled;
				_runningShutdown = false;
				_finalClose = false;
			});
			try {
				Enabled = false;
				// Let the cancelled native close unwind before requesting the final close, even for synchronous tasks.
				await Task.Yield();
				var shutdownError = await Tools.Exceptions.ExecuteCapturingExceptionAsync(shutdown);
				_finalClose = true;
				Close();
				// Closing the last window can uninstall its context; finish the approved exit inline before its message loop ends.
				var completedContext = SynchronizationContext.Current;
				using var restoreContext = Tools.Scope.ExecuteOnDispose(() => SynchronizationContext.SetSynchronizationContext(completedContext));
				SynchronizationContext.SetSynchronizationContext(closeContext);
				completion.TrySetResult(new ApplicationCloseResult(IsDisposed, shutdownError));
			} catch (Exception error) {
				var completedContext = SynchronizationContext.Current;
				using var restoreContext = Tools.Scope.ExecuteOnDispose(() => SynchronizationContext.SetSynchronizationContext(completedContext));
				SynchronizationContext.SetSynchronizationContext(closeContext);
				completion.TrySetException(error);
			}
			return;
		}
		// A session that is ending is not held up by a question, which nobody may be there to answer
		if (SuppressExitConfirmation && Application == null && Args.CloseReason == CloseReason.WindowsShutDown) {
			ApplicationExiting = true;
			FireApplicationExitingEvent(Args);
			ApplicationExiting = !Args.Cancel;
			return;
		}

		// WinForms cannot await a closing event. Cancel this attempt and close again after confirmation.
		Args.Cancel = true;
		if (_confirmingExit)
			return;
		_confirmingExit = true;
		ApplicationExiting = true;
		using var ConfirmationScope = Tools.Scope.ExecuteOnDispose(() => {
			_confirmingExit = false;
			_nativeCloseApproved = false;
			if (!IsDisposed) {
				_exitConfirmed = false;
				ApplicationExiting = false;
				RestoreCloseAction();
			}
		});
		try {
			_nativeCloseApproved = Application != null;
			await Task.Yield();
			if (Application != null) {
				// A suppressed confirmation is answered in ConfirmApplicationExitAsync. The exit is not forced, which would skip the guards
				// where the screens answer their close questions.
				await Application.ExitAsync();
				return;
			}
			if (!SuppressExitConfirmation && !await ConfirmExitAsync() || IsDisposed)
				return;
			var Cancellation = new CancelEventArgs();
			FireApplicationExitingEvent(Cancellation);
			if (Cancellation.Cancel)
				return;
			// What the window hosts is asked last, where the close can wait for an answer.
			if (!await ConfirmContentCloseAsync(_exitConfirmationCancellationToken) || IsDisposed)
				return;
			_exitConfirmed = true;
			Close();
		} catch (OperationCanceledException) {
			// Application disposal or cancellation can withdraw a pending exit request.
		} catch (Exception Error) {
			await ReportErrorAsync(Error);
		}
	}

	protected virtual async Task<bool> ConfirmExitAsync()
		=> await DialogEx.ShowAsync(this, SystemIconType.Question, "Confirm", "Are you sure you want to exit?", _exitConfirmationCancellationToken, "&No", "&Yes") == DialogExResult.Button2;

	protected virtual void OnApplicationExiting(CancelEventArgs cancelEventArgs) {
	}

	// Asks what the window hosts before a window without an application object exits; false keeps it open. An application asks
	// through its own exit guard instead.
	private protected virtual Task<bool> ConfirmContentCloseAsync(CancellationToken cancellationToken) => Task.FromResult(true);

	protected virtual void OnFirstTimeExecutedBySystem() {
	}

	protected virtual void OnFirstTimeExecutedByUser() {
	}

	protected virtual void OnNotFirstTimeExecutedBySystem() {
	}

	protected virtual void OnNotFirstTimeExecutedByUser() {
	}

	#endregion

	#region Form Properties

	private int NumberActivations { get; set; }

	private bool FirstActivationRaised { get; set; }

	#endregion

	#region IApplicationIconProvider Implementation

	public virtual Icon ApplicationIcon => Sphere10Framework.Instance.GetAppIcon() ?? Icon;

	#endregion

	#region IUserInterfaceServices Implementation

	public virtual void Exit(bool force = false) {
		if (IsDisposed)
			return;
		if (Application != null) {
			_ = ObserveApplicationExit(Application.ExitAsync(force));
			return;
		}
		if (force)
			Sphere10Framework.Instance.TerminateApplication(0);
		if (IsHandleCreated)
			this.InvokeEx(ExitInternal);
		else
			ExitInternal();

		void ExitInternal() {
			// File > Exit also closes forms configured to hide or minimize with the window close button.
			_closeActionBeforeExit ??= CloseAction;
			CloseAction = FormCloseAction.Close;
			Close();
			if (!_confirmingExit && !IsDisposed)
				RestoreCloseAction();
		}
	}

	public virtual void ExecuteInUIFriendlyContext(Action function, bool executeAsync = false) {
		if (executeAsync) {
			BeginInvoke(function);
		} else {
			Invoke(function);
		}
	}

	protected override void WndProc(ref Message m) {
		if (m.Msg == WinAPI.USER32.WM_QUERYENDSESSION) {
			// CloseActions Hide | Minimize will hold up session shutdown, and SystemEvents doesn't get fired!
			CloseAction = FormCloseAction.Close;
			SuppressExitConfirmation = true;
			if (Application != null) {
				var exit = Application.ExitAsync(true);
				m.Result = exit.IsCompletedSuccessfully && !exit.Result ? IntPtr.Zero : new IntPtr(1);
				_ = ObserveApplicationExit(exit);
				return;
			}
		}
		base.WndProc(ref m);
	}

	private void RestoreCloseAction() {
		if (_closeActionBeforeExit.HasValue) {
			CloseAction = _closeActionBeforeExit.Value;
			_closeActionBeforeExit = null;
		}
	}

	public virtual bool ApplicationExiting {
		get => _applicationExiting || _confirmingExit;
		set => _applicationExiting = value;
	}

	public virtual string Status { get; set; }

	/// <summary>The window's loading indicator. <see cref="MainForm"/> shows it in its status bar.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public virtual ILoadingIndicator LoadingIndicator { get; } = new LoadingIndicator();

	private async Task ObserveApplicationExit(Task<bool> exit) {
		try {
			await exit;
		} catch (OperationCanceledException) {
			// UI exit requests do not report expected cancellation as an application error.
		} catch (Exception error) {
			if (IsDisposed)
				SystemLog.Exception(error);
			else
				await ReportErrorAsync(error);
		}
	}




	public virtual object PrimaryUIController => this;

	#endregion

	#region IUserNotificationServices Implementation

	public virtual Task ShowSendCommentDialog()
		=> this.InvokeAsyncEx(_ => Sphere10Framework.Instance.ServiceProvider.GetService<IProductSendCommentsDialog>().ShowDialogAsync(this));

	public virtual Task ShowSubmitBugReportDialog()
		=> this.InvokeAsyncEx(_ => Sphere10Framework.Instance.ServiceProvider.GetService<IProductReportBugDialog>().ShowDialogAsync(this));

	public virtual Task ShowRequestFeatureDialog()
		=> this.InvokeAsyncEx(_ => Sphere10Framework.Instance.ServiceProvider.GetService<IProductRequestFeatureDialog>().ShowDialogAsync(this));

	public virtual Task ShowAboutBox()
		=> this.InvokeAsyncEx(async _ => {
			using var scope = Sphere10Framework.Instance.ServiceProvider.CreateScope();
			var about = scope.ServiceProvider.GetRequiredService<IAboutBox>();
			await about.ShowDialogAsync(this);
		});

	public virtual Task ReportErrorAsync(Exception error, CancellationToken cancellationToken = default)
		=> ExceptionDialog.ShowAsync(this, error, cancellationToken);

	public virtual Task ReportErrorAsync(string message, CancellationToken cancellationToken = default)
		=> ReportErrorAsync("Unexpected Error", message, cancellationToken);

	public virtual Task ReportErrorAsync(string title, string message, CancellationToken cancellationToken = default)
		=> this.InvokeAsyncEx(_ => DialogEx.ShowAsync(this, SystemIconType.Error, title, message, cancellationToken, "OK"));

	public virtual Task ReportFatalErrorAsync(string title, string message, CancellationToken cancellationToken = default)
		=> this.InvokeAsyncEx(async _ => {
			await ReportErrorAsync(title, message, cancellationToken);
			Exit(true);
		});

	public virtual Task ReportInfoAsync(string title, string message, CancellationToken cancellationToken = default)
		=> this.InvokeAsyncEx(_ => DialogEx.ShowAsync(this, SystemIconType.Information, title, message, cancellationToken, "OK"));

	public virtual Task ReportWarningAsync(string title, string message, CancellationToken cancellationToken = default)
		=> this.InvokeAsyncEx(_ => DialogEx.ShowAsync(this, SystemIconType.Warning, title, message, cancellationToken, "OK"));

	public bool AskYN(string question) {
		// The synchronous interface must pump a modal message loop instead of blocking an async task.
		var Answer = false;
		this.InvokeEx(() => {
			Answer = MessageBox.Show(this, question, "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
		});
		return Answer;
	}

	#endregion

	#region Auxillary Methods



	private void FireFirstActivatedEvent() {
		OnFirstActivated();
		if (FirstActivation != null) {
			FirstActivation(this, EventArgs.Empty);
		}
	}

	private void FireApplicationExitingEvent(CancelEventArgs cancelEvent) {
		OnApplicationExiting(cancelEvent);
		if (cancelEvent.Cancel)
			return;
		// Call each observer, if any one decides to cancel abort do not notify remaining observers
		if (ApplicationExitingEvent != null) {
			foreach (EventHandler<CancelEventArgs> exitHandler in ApplicationExitingEvent.GetInvocationList()) {
				exitHandler(this, cancelEvent);
				if (cancelEvent.Cancel) {
					break;
				}
			}
		}
	}

	private void FireFirstTimeExecutedBySystemEvent() {
		OnFirstTimeExecutedBySystem();
		if (FirstTimeExecutedBySystemEvent != null) {
			FirstTimeExecutedBySystemEvent(this, EventArgs.Empty);
		}
	}

	private void FireFirstTimeExecutedByUserEvent() {
		OnFirstTimeExecutedByUser();
		if (FirstTimeExecutedByUserEvent != null) {
			FirstTimeExecutedByUserEvent(this, EventArgs.Empty);
		}
	}

	private void FireNotFirstTimeExecutedBySystemEvent() {
		OnNotFirstTimeExecutedBySystem();
		if (NotFirstTimeExecutedBySystemEvent != null) {
			NotFirstTimeExecutedBySystemEvent(this, EventArgs.Empty);
		}
	}

	private void FireNotFirstTimeExecutedByUserEvent() {
		OnNotFirstTimeExecutedByUser();
		if (NotFirstTimeExecutedByUserEvent != null) {
			NotFirstTimeExecutedByUserEvent(this, EventArgs.Empty);
		}
	}

	private async void ApplicationOnThreadException(object sender, ThreadExceptionEventArgs threadExceptionEventArgs) {
		await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => ReportErrorAsync(threadExceptionEventArgs.Exception));
	}

	#endregion

}

