// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Application;
using Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>Selects optional file, application, screen or standard-stream logging through a wizard.</summary>
[DefaultEvent(nameof(LoggingStateChanged))]
public partial class LogOutputSelectorControl : UserControlEx, IAsyncDisposable {
	/// <summary>Raised on the owner UI thread after configuration validation and before output IO. Throw to reject the proposed configuration.</summary>
	public event EventHandlerEx<LogOutputConfiguration> LoggingStarting;
	public event EventHandlerEx LoggingStateChanged;
	public event EventHandlerEx<Exception> LoggingFailed;

	private readonly NoOpLogger _inactiveLogger = new();
	private readonly int _ownerThreadId;
	// Guards the output state that workers read or write too: the active session, the drain of closed sessions, the last error, a failure
	// waiting for the UI, whether its notification is queued, whether notifications have ended and whether a stop is draining. It is taken
	// for a moment, and never while a session, an event handler or the UI is called.
	private readonly SynchronizedObject _outputScope = new();
	private LogOutputConfiguration _configuration = new();
	private LogOutputSession _activeSession;
	private Exception _lastError;
	private Exception _pendingFailure;
	private bool _failureNotificationQueued;
	private bool _notificationsDisposed;
	private bool _updatingControls;
	private bool _configuring;
	private bool _detailsOpen;
	private bool _hasConfiguration;
	private bool _initialized;
	private bool _lastNotifiedLoggingState;
	private readonly List<LogScreen> _logScreens = new();
	private LogScreen _activeLogScreen;
	private ApplicationScreenHost _standaloneScreenHost;
	private Task _pendingDrain = Task.CompletedTask;
	private bool _stopping;

	public LogOutputSelectorControl() {
		_ownerThreadId = Environment.CurrentManagedThreadId;
		InitializeComponent();
		_initialized = true;
		UpdateUiState();
	}

	/// <summary>The borrowed application logger offered by the wizard. The control never changes its options or disposes it.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ILogger ApplicationLogger { get; set; }

	/// <summary>An optional borrowed host, useful when the selector is contributed through a ToolStripControlHost.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public IApplicationScreenHost ScreenHost { get; set; }

	/// <summary>The source name displayed as Log Output - NAME. Empty or generic values use the owning screen or window.</summary>
	[Category("Appearance"), DefaultValue("Log Output")]
	public string ScreenTitle { get; set; } = "Log Output";

	/// <summary>Text shown beside the logging check box, such as "Log Output". Empty by default, leaving a compact check box that names itself
	/// only in its tool tip.</summary>
	[Category("Appearance"), DefaultValue("")]
	public string Caption {
		get => _loggingCheckBox.Text;
		set => _loggingCheckBox.Text = value ?? string.Empty;
	}

	/// <summary>The current selected logger, or an actual NoOpLogger when inactive. Fetch again after a state change to use the new output.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ILogger Logger {
		get {
			var session = ActiveSession;
			return session?.IsLogging == true ? session : _inactiveLogger;
		}
	}

	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool IsLogging => ActiveSession?.IsLogging == true;

	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool HasConfiguration => _hasConfiguration;

	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public Exception LastError {
		get {
			using (_outputScope.EnterReadScope())
				return _lastError;
		}
		private set {
			using (_outputScope.EnterWriteScope())
				_lastError = value;
		}
	}

	/// <summary>Queues an information entry without file IO or UI dispatch waits on the caller. Returns false while off or when the bounded queue is full.</summary>
	public bool EnqueueInfo(string message) => ActiveSession?.EnqueueInfo(message) == true;

	/// <summary>Queues a record with its own capture timestamp, bypassing the optional processing-time prefix when requested.</summary>
	public bool EnqueueInfo(string message, bool includesTimestamp) => ActiveSession?.EnqueueInfo(message, includesTimestamp) == true;

	/// <summary>Completes when all entries accepted before this call have been written. It requires no UI continuation.</summary>
	public Task FlushLoggingAsync() {
		// The session and the drain are read together, so a session that is closing is seen either open or in the drain
		LogOutputSession session;
		Task preceding;
		using (_outputScope.EnterReadScope()) {
			session = _activeSession;
			preceding = _pendingDrain;
		}
		return session == null ? preceding : Task.WhenAll(preceding, session.FlushAsync());
	}

	/// <summary>A defensive copy of the selected options. Setting options does not open output; stop active logging before changing them.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public LogOutputConfiguration Configuration {
		get {
			var configuration = _configuration.Clone();
			var session = ActiveSession;
			if (session?.IsLogging == true)
				configuration.Options = session.Options;
			return configuration;
		}
		set {
			EnsureOwnerThread();
			Guard.Ensure(!IsLogging && !_configuring, "Stop logging before replacing its configuration.");
			Guard.ArgumentNotNull(value, nameof(value));
			_configuration = value.Clone();
			_hasConfiguration = false;
			UpdateUiState();
		}
	}

	/// <summary>Starts an explicitly configured output without showing a wizard. Call on the creating UI thread.</summary>
	public void StartLogging() => StartLogging(_configuration);

	public void StartLogging(LogOutputConfiguration configuration) {
		EnsureOwnerThread();
		Guard.Ensure(!Tools.Runtime.IsDesignMode, "Logging cannot start on the design surface.");
		NotifyPendingFailure();
		Guard.Ensure(!IsLogging, "Stop logging before starting another output.");
		Guard.Ensure(!Stopping, "Wait for the previous logging output to finish closing.");
		Guard.ArgumentNotNull(configuration, nameof(configuration));
		try {
			var normalized = configuration.ValidateAndNormalize();
			LoggingStarting?.Invoke(normalized.Clone());
			var session = CreateSession(normalized);
			session.LoggingFailed += OnLoggerFailed;
			ExchangeActiveSession(session)?.Dispose();
			_configuration = normalized;
			_hasConfiguration = true;
			_rememberedEnabled = true;
			// A drain that has ended is observed and dropped
			using (_outputScope.EnterWriteScope()) {
				_lastError = null;
				if (_pendingDrain.IsCompleted) {
					_ = _pendingDrain.Exception;
					_pendingDrain = Task.CompletedTask;
				}
			}
		} catch (Exception error) {
			LastError = error;
			UpdateUiState();
			NotifyLoggingStateChanged();
			throw;
		}
		AcceptLogOutputSettings();
		UpdateUiState();
		NotifyLoggingStateChanged();
	}

	/// <summary>Joins outstanding writes before closing owned file output. Disables future borrowed-output writes without waiting for external callbacks already dispatched.</summary>
	public void StopLogging() {
		EnsureOwnerThread();
		var session = DetachSession(userStopped: true, out var stateError);
		session?.Dispose();
		if (stateError != null)
			ExceptionDispatchInfo.Capture(stateError).Throw();
	}

	/// <summary>Turns output off, drains accepted queued entries and closes owned file output without blocking the UI.</summary>
	public Task StopLoggingAsync() {
		EnsureOwnerThread();
		using (_outputScope.EnterWriteScope()) {
			if (_stopping)
				return _pendingDrain;
			_stopping = true;
		}
		DetachSession(userStopped: true, out var stateError);
		var completion = CompleteStopAsync(PendingDrain, stateError);
		PendingDrain = completion;
		return completion;
	}

	/// <summary>Disposes the control on its UI thread, preserving the remembered enabled choice. The returned drain needs no later UI continuation.
	/// Hosted log views remain available through their host; a standalone fallback host is owned by this control.</summary>
	public ValueTask DisposeAsync() {
		if (IsDisposed)
			return new ValueTask(PendingDrain);
		EnsureOwnerThread();
		DetachSession(userStopped: false, out var stateError);
		var stateCompletion = stateError == null ? Task.CompletedTask : Task.FromException(stateError);
		using (_outputScope.EnterWriteScope())
			_pendingDrain = Task.WhenAll(_pendingDrain, stateCompletion);
		Dispose();
		return new ValueTask(PendingDrain);
	}

	/// <summary>Shows output, file/rolling, formatting and review steps. Cancellation never opens output.</summary>
	public async Task<bool> ConfigureAsync(IWin32Window owner = null) {
		EnsureOwnerThread();
		Guard.Ensure(!Tools.Runtime.IsDesignMode, "Logging cannot be configured on the design surface.");
		Guard.Ensure(!_configuring, "The logging wizard is already open.");
		_configuring = true;
		UpdateUiState();
		using var configurationScope = Tools.Scope.ExecuteOnDispose(() => {
			_configuring = false;
			if (!IsDisposed && !Disposing)
				UpdateUiState();
		});
		using var wizard = CreateConfigurationWizard(Configuration);
		var parent = owner as Form ?? (owner as Control)?.FindForm() ?? FindForm();
		return await wizard.Start(parent) == WizardResult.Success;
	}

	/// <summary>Shows current details and a Change button. Opening or cancelling this dialog does not interrupt active output.</summary>
	public async Task ShowConfigurationAsync(IWin32Window owner = null) {
		EnsureOwnerThread();
		Guard.Ensure(!Tools.Runtime.IsDesignMode, "Logging cannot be configured on the design surface.");
		Guard.Ensure(!_configuring && !_detailsOpen, "Logging configuration is already open.");
		_detailsOpen = true;
		UpdateUiState();
		using var dialogScope = Tools.Scope.ExecuteOnDispose(() => {
			_detailsOpen = false;
			if (!IsDisposed && !Disposing)
				UpdateUiState();
		});
		using var dialog = new LogOutputConfigurationDialog();
		dialog.Bind(this);
		var parent = owner as Form ?? (owner as Control)?.FindForm() ?? FindForm();
		await dialog.ShowDialogAsync(parent);
	}

	public string GetDetailsText() {
		var state = IsLogging ? "Logging Is On." : "Logging Is Off.";
		if (_hasConfiguration)
			state += Environment.NewLine + Configuration.Describe();
		else
			state += Environment.NewLine + "No logging output has been selected.";
		if (LastError != null)
			state += Environment.NewLine + "Last Output Error: " + LastError.Message;
		if (LastSettingsError != null)
			state += Environment.NewLine + "Preferences Could Not Be Saved Or Restored: " + LastSettingsError.Message;
		return state;
	}

	/// <summary>Reports compact content dimensions to standalone layouts and autosizing native toolbar hosts.</summary>
	public override Size GetPreferredSize(Size proposedSize) {
		if (_layoutPanel == null)
			return base.GetPreferredSize(proposedSize);
		var content = _layoutPanel.GetPreferredSize(proposedSize);
		return new Size(Math.Max(LogicalToDeviceUnits(48), content.Width + Padding.Horizontal), Math.Max(LogicalToDeviceUnits(26), content.Height + Padding.Vertical));
	}

	/// <summary>Restores optional preferences after the owner has assigned its application logger and preflight/failure handlers.
	/// Returns false when no stable identity/provider is available yet, allowing the owner to retry after initialization.</summary>
	public bool RestoreSettings() {
		if (!CanRestoreSettings(out var key, out var provider, out var answer))
			return answer;
		var exists = false;
		LogOutputSelectorSettings settings = null;
		Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
			exists = provider.ContainsSetting(typeof(LogOutputSelectorSettings), key);
			settings = provider.Get<LogOutputSelectorSettings>(key);
		}, out var readError);
		ApplyRestoredSettings(provider, key, exists, settings, readError);
		return true;
	}

	/// <summary>Restores optional preferences as <see cref="RestoreSettings"/> does, but reads the settings store on a worker, so a slow store does not
	/// hold the UI thread; remembered output then starts on this thread. A call while a read runs joins it, and its token ends only its own wait.</summary>
	public async Task<bool> RestoreSettingsAsync(CancellationToken cancellationToken = default) {
		if (!CanRestoreSettings(out var key, out var provider, out var answer))
			return answer;
		_settingsRestore ??= ReadAndApplySettingsAsync(provider, key);
		await _settingsRestore.WaitAsync(cancellationToken);
		return true;
	}

	// Answers whether preferences still need reading; otherwise the answer is RestoreSettings' result (true once restored or owned by a screen).
	private bool CanRestoreSettings(out string key, out ISettingsProvider provider, out bool answer) {
		EnsureOwnerThread();
		key = null;
		provider = null;
		answer = !(DesignMode || Tools.Runtime.IsDesignMode) && (_ownsPreferences || _restoreCompleted);
		if (answer || DesignMode || Tools.Runtime.IsDesignMode)
			return false;
		key = ResolveLogSettingsKey();
		return key != null && TryGetSettingsProvider(out provider);
	}

	private async Task ReadAndApplySettingsAsync(ISettingsProvider provider, string key) {
		var exists = false;
		LogOutputSelectorSettings settings = null;
		Exception readError = null;
		await Task.Run(() => Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
			exists = provider.ContainsSetting(typeof(LogOutputSelectorSettings), key);
			settings = provider.Get<LogOutputSelectorSettings>(key);
		}, out readError));
		// Preferences the screen took over, or a synchronous restore, while the read ran take precedence.
		if (!IsDisposed && !Disposing && !_ownsPreferences && !_restoreCompleted)
			ApplyRestoredSettings(provider, key, exists, settings, readError);
	}

	// Runs on the owner thread. A failed read or invalid remembered values are recorded, and the selector keeps working without them.
	private void ApplyRestoredSettings(ISettingsProvider provider, string key, bool exists, LogOutputSelectorSettings settings, Exception readError) {
		_restoringSettings = true;
		using var restoreScope = Tools.Scope.ExecuteOnDispose(() => _restoringSettings = false);
		var error = readError;
		if (error == null) {
			Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
				_outputSettingsProvider = provider;
				_outputSettings = settings;
				_restoreCompleted = true;
				// A choice already accepted by this instance takes precedence over older stored preferences.
				if (_hasConfiguration || !exists || !_outputSettings.HasConfiguration || _outputSettings.Configuration?.RememberAfterClose != true)
					return;
				_configuration = _outputSettings.Configuration.ValidateOptionsAndNormalize();
				_hasConfiguration = true;
				_rememberedEnabled = _outputSettings.IsLogging;
				if (_rememberedEnabled)
					Tools.Exceptions.Execute(StartLogging, startError => LoggingFailed?.Invoke(startError));
				UpdateUiState();
			}, out error);
			if (error == null)
				return;
		}
		_restoreCompleted = true;
		RecordSettingsFailure(error, "Could not restore logging preferences.");
		if (_outputSettings == null)
			Tools.Exceptions.Execute(() => {
				_outputSettings = (LogOutputSelectorSettings)provider.NewSetting(typeof(LogOutputSelectorSettings), key);
			}, recoveryError => RecordSettingsFailure(recoveryError, "Could not initialize logging preferences."));
		UpdateUiState();
	}

	private LogOutputSession DetachSession(bool userStopped, out Exception stateError) {
		NotifyPendingFailure();
		_configuration = Configuration;
		var enabledChoiceChanged = userStopped && _rememberedEnabled;
		if (userStopped)
			_rememberedEnabled = false;
		var session = CloseActiveSession();
		if (enabledChoiceChanged)
			AcceptLogOutputSettings();
		UpdateUiState();
		Tools.Exceptions.ExecuteCapturingException(() => NotifyLoggingStateChanged(), out stateError);
		return session;
	}

	private LogOutputSession CloseActiveSession() {
		var session = ActiveSession;
		if (session == null)
			return null;
		// Publish the actual drain and remove the session together, before notifying consumers. A worker
		// flushing during this transition sees either the old session or its retained drain.
		var disposal = session.DisposeAsync();
		Task completion;
		using (_outputScope.EnterWriteScope()) {
			completion = _pendingDrain = Task.WhenAll(_pendingDrain, disposal);
			_activeSession = null;
		}
		_activeLogScreen = null;
		session.LoggingFailed -= OnLoggerFailed;
		_ = completion.ContinueWith(task => { _ = task.Exception; }, CancellationToken.None,
			TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
		return session;
	}

	private async Task CompleteStopAsync(Task drain, Exception stateError) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			await drain.ConfigureAwait(false);
		}).ConfigureAwait(false);
		error ??= stateError;
		// The stop ends on this worker; the UI is told outside the scope
		bool notificationsDisposed;
		using (_outputScope.EnterWriteScope()) {
			_stopping = false;
			if (error != null)
				_lastError = error;
			notificationsDisposed = _notificationsDisposed;
		}
		if (!notificationsDisposed && IsHandleCreated) {
			Tools.Exceptions.ExecuteCapturingException<InvalidOperationException>(() => BeginInvoke((Action)(() => {
				if (IsDisposed || Disposing)
					return;
				UpdateUiState();
				if (error != null)
					LoggingFailed?.Invoke(error);
			})), out var dispatchError);
		}
		if (error != null)
			ExceptionDispatchInfo.Capture(error).Throw();
	}

	/// <summary>Creates the shared native wizard; override only to extend the existing workflow.</summary>
	protected virtual WinFormsActionWizard<LogOutputConfiguration> CreateConfigurationWizard(LogOutputConfiguration configuration) =>
		new WinFormsWizardBuilder<LogOutputConfiguration>()
			.WithTitle("Log Output")
			.WithModel(configuration)
			.AddLogOutputSteps(ApplicationLogger != null)
			.OnFinished(async selected => {
				var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(() => ApplyConfigurationAsync(selected));
				if (error != null)
					LoggingFailed?.Invoke(error);
				return error == null ? Result.Success : Result.Error(error.ToUserMessage());
			})
			.OnCancelled(_ => Result.Success)
			.Build();

	protected override void OnHandleCreated(EventArgs e) {
		base.OnHandleCreated(e);
		if (_initialized)
			NotifyPendingFailure();
	}

	protected override void OnHandleDestroyed(EventArgs e) {
		using (_outputScope.EnterWriteScope())
			_failureNotificationQueued = false;
		base.OnHandleDestroyed(e);
	}

	private void EnsureOwnerThread() {
		Guard.Ensure(Environment.CurrentManagedThreadId == _ownerThreadId, "Configure and start/stop logging on the control's creating UI thread.");
		ObjectDisposedException.ThrowIf(IsDisposed || Disposing, this);
	}

	private void UpdateUiState() {
		_updatingControls = true;
		using var controlsScope = Tools.Scope.ExecuteOnDispose(() => _updatingControls = false);
		var stopping = Stopping;
		_loggingCheckBox.Checked = IsLogging;
		_loggingCheckBox.Enabled = !_configuring && !_detailsOpen && !stopping;
		_configureButton.Enabled = !_configuring && !_detailsOpen && !stopping;
		_loggingCheckBox.AccessibleDescription = GetDetailsText();
	}

	// Retain native themed button feedback and draw the log-document glyph at the owning window's DPI.
	private void ConfigureButtonPaint(object sender, PaintEventArgs args) {
		var scale = _configureButton.DeviceDpi / 96F;
		var width = 12 * scale;
		var height = 14 * scale;
		var left = (_configureButton.ClientSize.Width - width) / 2;
		var top = (_configureButton.ClientSize.Height - height) / 2;
		var state = args.Graphics.Save();
		using var restore = Tools.Scope.ExecuteOnDispose(() => args.Graphics.Restore(state));
		args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using var stroke = new Pen(_configureButton.Enabled ? _configureButton.ForeColor : SystemColors.GrayText, Math.Max(1, scale));
		args.Graphics.DrawLines(stroke, new[] {
			new PointF(left, top), new PointF(left + 8 * scale, top), new PointF(left + width, top + 4 * scale),
			new PointF(left + width, top + height), new PointF(left, top + height), new PointF(left, top)
		});
		args.Graphics.DrawLines(stroke, new[] { new PointF(left + 8 * scale, top), new PointF(left + 8 * scale, top + 4 * scale), new PointF(left + width, top + 4 * scale) });
		for (var line = 0; line < 3; line++) {
			var y = top + (6 + line * 3) * scale;
			args.Graphics.DrawLine(stroke, left + 3 * scale, y, left + 9 * scale, y);
		}
	}

	private async void LoggingCheckedChanged(object sender, EventArgs e) {
		if (_updatingControls || Tools.Runtime.IsDesignMode)
			return;
		var requested = _loggingCheckBox.Checked;
		UpdateUiState();
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			if (requested) {
				if (_hasConfiguration)
					StartLogging();
				else
					await ConfigureAsync();
			} else
				await StopLoggingAsync();
		});
		if (error != null) {
			LastError = error;
			UpdateUiState();
			LoggingFailed?.Invoke(error);
			await DialogEx.ShowAsync(FindForm(), SystemIconType.Error, "Log Output", error.ToUserMessage(), "OK");
		}
	}

	private async void ConfigureButtonClick(object sender, EventArgs e) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			await ShowConfigurationAsync();
		});
		if (error != null) {
			LastError = error;
			UpdateUiState();
			LoggingFailed?.Invoke(error);
			await DialogEx.ShowAsync(FindForm(), SystemIconType.Error, "Log Output", error.ToUserMessage(), "OK");
		}
	}

	// Runs on the thread whose write failed. The failure is recorded under the scope; the UI is notified, or one notification queued, outside it.
	private void OnLoggerFailed(Exception error) {
		var onOwnerThread = Environment.CurrentManagedThreadId == _ownerThreadId;
		var canDispatch = !onOwnerThread && IsHandleCreated;
		var dispatch = false;
		using (_outputScope.EnterWriteScope()) {
			if (_notificationsDisposed)
				return;
			_lastError = error;
			_pendingFailure = error;
			if (canDispatch && !_failureNotificationQueued)
				dispatch = _failureNotificationQueued = true;
		}
		if (onOwnerThread)
			NotifyPendingFailure();
		else if (dispatch) {
			Tools.Exceptions.ExecuteCapturingException<InvalidOperationException>(() => BeginInvoke((Action)NotifyPendingFailure), out var dispatchError);
			if (dispatchError != null)
				using (_outputScope.EnterWriteScope())
					_failureNotificationQueued = false;
		}
	}

	private void NotifyPendingFailure() {
		// Take the pending failure, then notify outside the scope
		var controlDisposed = IsDisposed || Disposing;
		Exception error;
		using (_outputScope.EnterWriteScope()) {
			_failureNotificationQueued = false;
			if (_notificationsDisposed || controlDisposed)
				return;
			error = _pendingFailure;
			_pendingFailure = null;
		}
		if (error == null)
			return;
		UpdateUiState();
		NotifyLoggingStateChanged();
		LoggingFailed?.Invoke(error);
	}

	private void NotifyLoggingStateChanged(bool loggerReplaced = false) {
		var active = IsLogging;
		if (active == _lastNotifiedLoggingState && !loggerReplaced || NotificationsDisposed)
			return;
		_lastNotifiedLoggingState = active;
		LoggingStateChanged?.Invoke();
	}

	private async Task ApplyConfigurationAsync(LogOutputConfiguration configuration) {
		if (!IsLogging) {
			StartLogging(configuration);
			return;
		}
		// Validate and let the consumer veto before interrupting its accepted output.
		LogOutputConfiguration normalized;
		try {
			normalized = configuration.ValidateAndNormalize();
			LoggingStarting?.Invoke(normalized.Clone());
		} catch (Exception error) {
			LastError = error;
			UpdateUiState();
			throw;
		}
		var previousConfiguration = Configuration;
		CloseActiveSession();
		var drain = PendingDrain;
		try {
			await drain;
			if (OutputLifetimeEnded)
				return;
			var session = CreateSession(normalized);
			session.LoggingFailed += OnLoggerFailed;
			ExchangeActiveSession(session);
		} catch (Exception error) {
			if (OutputLifetimeEnded) {
				CloseActiveSession();
				return;
			}
			// Cancellation never reaches this boundary. A failed Finish recovers the old output when possible.
			LastError = error;
			try {
				var recovered = CreateSession(previousConfiguration);
				recovered.LoggingFailed += OnLoggerFailed;
				ExchangeActiveSession(recovered)?.Dispose();
			} catch (Exception recoveryError) {
				LastError = new AggregateException("The changed output failed and the previous output could not be reopened.", error, recoveryError);
			}
			if (OutputLifetimeEnded) {
				CloseActiveSession();
				return;
			}
			UpdateUiState();
			NotifyLoggingStateChanged(loggerReplaced: true);
			throw;
		}
		if (OutputLifetimeEnded) {
			CloseActiveSession();
			return;
		}
		_configuration = normalized;
		_hasConfiguration = true;
		_rememberedEnabled = true;
		LastError = null;
		AcceptLogOutputSettings();
		UpdateUiState();
		NotifyLoggingStateChanged(loggerReplaced: true);
	}

	// The active session, which workers read to queue entries
	private LogOutputSession ActiveSession {
		get {
			using (_outputScope.EnterReadScope())
				return _activeSession;
		}
	}

	// The drain of closed sessions, which workers join to flush
	private Task PendingDrain {
		get {
			using (_outputScope.EnterReadScope())
				return _pendingDrain;
		}
		set {
			using (_outputScope.EnterWriteScope())
				_pendingDrain = value;
		}
	}

	// Whether a stop is draining. The drain's worker clears it.
	private bool Stopping {
		get {
			using (_outputScope.EnterReadScope())
				return _stopping;
		}
	}

	private bool NotificationsDisposed {
		get {
			using (_outputScope.EnterReadScope())
				return _notificationsDisposed;
		}
	}

	private bool OutputLifetimeEnded => NotificationsDisposed || IsDisposed || Disposing;

	// Publishes a session and returns the one it replaced, which the caller disposes outside the scope.
	private LogOutputSession ExchangeActiveSession(LogOutputSession session) {
		using (_outputScope.EnterWriteScope()) {
			var previous = _activeSession;
			_activeSession = session;
			return previous;
		}
	}

	private void DisposeLogger() {
		using (_outputScope.EnterWriteScope()) {
			_notificationsDisposed = true;
			_pendingFailure = null;
		}
		CloseActiveSession()?.Dispose();
		foreach (var screen in _logScreens)
			screen.ScreenDestroyed -= OutputScreenDestroyed;
		_logScreens.Clear();
		_activeLogScreen = null;
		_standaloneScreenHost?.Dispose();
		_standaloneScreenHost = null;
	}

	private LogOutputSession CreateSession(LogOutputConfiguration configuration) {
		if (configuration.Destination != LogOutputDestination.Screen)
			return LogOutputSession.Create(configuration, ApplicationLogger);
		var host = ResolveScreenHost();
		var title = ResolveLogScreenTitle(host);
		// Re-enabling continues in this selector's open log view, docked or undocked, rather than opening another.
		if (FindOpenLogScreen() is { } existing) {
			existing.Title = title;
			// A docked view stays in its tab when the active screen refuses to hide; its output still resumes there.
			existing.Host.ShowScreen(existing);
			var resumed = LogOutputSession.Create(configuration, existing.Logger);
			_activeLogScreen = existing;
			return resumed;
		}
		if (host == null || host.ScreenMode != ScreenMode.MultiView) {
			_standaloneScreenHost ??= new ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
			host = _standaloneScreenHost;
		}
		var screen = new LogScreen { Title = title };
		if (!ReferenceEquals(host, _standaloneScreenHost))
			screen.Block = ResolveScreenBlock(host);
		var shown = false;
		using var failedScreen = Tools.Scope.ExecuteOnDispose(() => {
			if (!shown)
				screen.Dispose();
		});
		Guard.Ensure(host.ShowScreenUndocked(screen), "The screen host did not accept the log output screen.");
		if (ReferenceEquals(host, _standaloneScreenHost) && screen.FindForm() is { } window && FindForm() is { } owner)
			window.Owner = owner;
		var session = LogOutputSession.Create(configuration, screen.Logger);
		screen.ScreenDestroyed += OutputScreenDestroyed;
		_logScreens.Add(screen);
		_activeLogScreen = screen;
		shown = true;
		return session;
	}

	private LogScreen FindOpenLogScreen() {
		for (var index = _logScreens.Count - 1; index >= 0; index--) {
			var screen = _logScreens[index];
			if (!screen.IsDisposed && !screen.Disposing && screen.Host != null)
				return screen;
		}
		return null;
	}

	private string ResolveLogScreenTitle(IApplicationScreenHost host) {
		var source = NormalizeScreenSourceName(ScreenTitle);
		for (Control control = this; source == null && control != null; control = control.Parent)
			if (control is ApplicationScreen screen)
				source = NormalizeScreenSourceName(screen.Title);
		var form = FindForm();
		if (source == null && form is ApplicationScreenForm detached)
			source = NormalizeScreenSourceName(detached.Screen.Title);
		if (source == null && host?.ActiveScreen is { } active && active is not LogScreen)
			source = NormalizeScreenSourceName(active.Title);
		source ??= NormalizeScreenSourceName(form?.Text);
		return "Log Output - " + (source ?? "Capture");
	}

	private static string NormalizeScreenSourceName(string title) {
		var source = title?.Trim();
		const string prefix = "Log Output - ";
		while (source?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true)
			source = source[prefix.Length..].Trim();
		return string.IsNullOrWhiteSpace(source) || source.Equals("Log Output", StringComparison.OrdinalIgnoreCase)
			|| source.Equals("Log Output -", StringComparison.OrdinalIgnoreCase) ? null : source;
	}

	private IApplicationBlock ResolveScreenBlock(IApplicationScreenHost host) {
		for (Control control = this; control != null; control = control.Parent) {
			if (control is ApplicationScreen screen && ReferenceEquals(screen.Host, host) && screen.Block != null)
				return screen.Block;
		}
		return host.ActiveScreen?.Block ?? host.ActiveBlock;
	}

	private IApplicationScreenHost ResolveScreenHost() {
		if (ScreenHost != null)
			return ScreenHost;
		for (Control control = this; control != null; control = control.Parent) {
			if (control is ApplicationScreen { Host: { } host })
				return host;
			if (control is IApplicationScreenHost owningHost)
				return owningHost;
		}
		// ToolStripControlHost controls belong to the strip, which can live on the main frame
		// or a detached screen window instead of beneath the contributing screen.
		var form = FindForm();
		if (form is ApplicationScreenForm detached)
			return detached.Screen.Host;
		if (form is MainForm main)
			return main.ScreenHost;
		return FindScreenHost(form);
	}

	private static IApplicationScreenHost FindScreenHost(Control parent) {
		if (parent == null)
			return null;
		if (parent is IApplicationScreenHost host)
			return host;
		foreach (Control child in parent.Controls) {
			if (FindScreenHost(child) is { } found)
				return found;
		}
		return null;
	}

	private LogOutputSelectorSettings _outputSettings;
	private ISettingsProvider _outputSettingsProvider;
	private string _settingsKey = string.Empty;
	private bool _restoreCompleted;
	private Task _settingsRestore;
	private bool _restoringSettings;
	private bool _settingsDirty;
	private bool _rememberedEnabled;
	private Exception _lastSettingsError;

	[Category("Behavior"), DefaultValue("")]
	[Description("Optional stable UserSettings ID. Otherwise the owning screen/control type and named child path identify remembered logging preferences.")]
	public string SettingsKey {
		get => _settingsKey;
		set {
			value ??= string.Empty;
			if (_settingsKey == value)
				return;
			EnsureOwnerThread();
			Guard.Ensure(!_restoreCompleted && _outputSettings == null, "Set SettingsKey before restoring or accepting logging preferences.");
			_settingsKey = value;
		}
	}

	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public Exception LastSettingsError => _lastSettingsError;

	private async void OutputScreenDestroyed(object sender, EventArgs args) {
		var screen = (LogScreen)sender;
		screen.ScreenDestroyed -= OutputScreenDestroyed;
		_logScreens.Remove(screen);
		if (ReferenceEquals(screen, _activeLogScreen))
			await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => await StopLoggingAsync().ConfigureAwait(false)).ConfigureAwait(false);
	}

	private void AcceptLogOutputSettings() {
		if (_restoringSettings || DesignMode || Tools.Runtime.IsDesignMode)
			return;
		if (_ownsPreferences) {
			Tools.Exceptions.ExecuteCapturingException<Exception>(() => NotifyPreferencesChanged(CapturePreferences()), out var error);
			if (error != null)
				RecordSettingsFailure(error, "Could not accept screen-owned logging preferences.");
			else
				_lastSettingsError = null;
			return;
		}
		_settingsDirty = true;
		SaveLogOutputSettings();
	}

	private void SaveLogOutputSettings() {
		if (_ownsPreferences || !_settingsDirty || _restoringSettings || DesignMode || Tools.Runtime.IsDesignMode)
			return;
		var key = ResolveLogSettingsKey();
		if (key == null)
			return;
		Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
			if (_outputSettings == null) {
				if (!TryGetSettingsProvider(out var provider))
					return;
				_outputSettings = provider.Get<LogOutputSelectorSettings>(key);
				_outputSettingsProvider = provider;
			}
			_restoreCompleted = true;
			if (!_hasConfiguration || !_configuration.RememberAfterClose) {
				_outputSettingsProvider.DeleteSetting(_outputSettings);
				_outputSettings = null;
				_outputSettingsProvider = null;
			} else {
				_outputSettings.HasConfiguration = true;
				_outputSettings.IsLogging = _rememberedEnabled;
				_outputSettings.Configuration = Configuration;
				_outputSettings.Save();
			}
			_settingsDirty = false;
			_lastSettingsError = null;
		}, out var error);
		if (error != null) {
			RecordSettingsFailure(error, "Could not save logging preferences.");
		}
	}

	private static bool TryGetSettingsProvider(out ISettingsProvider provider) {
		ISettingsProvider resolved = null;
		Tools.Exceptions.ExecuteCapturingException<InvalidOperationException>(() => resolved = UserSettings.Provider, out var error);
		provider = resolved;
		return error == null;
	}

	private string ResolveLogSettingsKey() {
		if (!string.IsNullOrWhiteSpace(_settingsKey))
			return _settingsKey;
		var path = new List<string>();
		for (var control = (Control)this; control != null; control = control.Parent) {
			if (control is ApplicationScreen || control != this && control is UserControl && control.GetType() != typeof(UserControl))
				return $"{control.GetType().FullName}.{string.Join(".", path)}";
			if (control is Form form) {
				if (form.GetType() == typeof(Form) && string.IsNullOrWhiteSpace(form.Name))
					return null;
				return $"{form.GetType().FullName}.{form.Name}.{string.Join(".", path)}";
			}
			if (!string.IsNullOrWhiteSpace(control.Name))
				path.Insert(0, control.Name);
		}
		return null;
	}

	private void RecordSettingsFailure(Exception error, string message) {
		_lastSettingsError = error;
		Tools.Exceptions.ExecuteCapturingException<System.Exception>(() => {
			(ApplicationLogger ?? SystemLog.Logger).Exception(error, message);
		}, out var capturedError);
	}
}
