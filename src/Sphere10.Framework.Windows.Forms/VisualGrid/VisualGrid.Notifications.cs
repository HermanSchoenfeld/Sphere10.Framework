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
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

// Observes the borrowed source and retains changes while presentation is inactive or editing.
// Throttle coalesces requests; this UI owner controls dispatch, admission and subscription lifetime.
public partial class VisualGrid {
	private readonly Throttle _sourceNotificationThrottle = new(TimeSpan.Zero);
	private readonly List<Control> _sourcePresentationAncestors = new();
	// The source raises changes on its own thread, so the observed source, whether presentation is active, whether a change waits
	// and the data publication version are guarded by this scope. It is never held while the source, the UI or the throttle is called.
	private readonly SynchronizedObject _sourceNotificationScope = new();
	private IDataSource<object> _observedSource;
	private EventHandlerEx _sourceChanged;
	private ApplicationScreen _sourcePresentationScreen;
	private IApplicationScreenHost _sourcePresentationHost;
	private bool _sourcePresentationActive;
	private bool _pendingSourceNotification;
	private int _sourceNotificationEdits;
	private bool _sourceNotificationRefreshing;

	private IDataSource<object> ObservedSource {
		get {
			using (_sourceNotificationScope.EnterReadScope())
				return _observedSource;
		}
	}

	private bool CanPresentSourceNotification {
		get {
			using (_sourceNotificationScope.EnterReadScope())
				if (!_sourcePresentationActive)
					return false;
			return !IsDisposed && !Disposing && IsHandleCreated && State == VisualState.Normal
				&& _crudCapabilities.HasFlag(DataSourceCapabilities.CanRead) && _sourceNotificationEdits == 0 && !IsPreferenceCellEditing();
		}
	}

	private void ObserveDataSourceNotifications(IDataSource<object> source, DataSourceCapabilities available) {
		if (!available.HasFlag(DataSourceCapabilities.CanNotify))
			return;
		using (_sourceNotificationScope.EnterWriteScope())
			_observedSource = source;
		_sourceChanged = () => {
			// The change is recorded under the scope and queued outside it
			if (!source.Capabilities.HasFlag(DataSourceCapabilities.CanNotify))
				return;
			using (_sourceNotificationScope.EnterWriteScope()) {
				if (!ReferenceEquals(source, _observedSource))
					return;
				NotifyDataSourceChanged();
				_pendingSourceNotification = true;
			}
			QueueDataSourceNotification();
		};
		source.Changed += _sourceChanged;
		VisibleChanged += SourcePresentationVisibleChanged;
		HandleCreated += SourcePresentationReady;
		Disposed += SourcePresentationDisposed;
		TrackSourcePresentation();
	}

	private void ReleaseDataSourceNotifications() {
		IDataSource<object> source;
		using (_sourceNotificationScope.EnterWriteScope()) {
			source = _observedSource;
			_observedSource = null;
			_sourcePresentationActive = false;
			_pendingSourceNotification = false;
		}
		if (source != null)
			source.Changed -= _sourceChanged;
		_sourceChanged = null;
		VisibleChanged -= SourcePresentationVisibleChanged;
		HandleCreated -= SourcePresentationReady;
		Disposed -= SourcePresentationDisposed;
		foreach (var ancestor in _sourcePresentationAncestors)
			ancestor.ParentChanged -= SourcePresentationReady;
		_sourcePresentationAncestors.Clear();
		ReleaseSourcePresentationScreen();
		if (_sourcePresentationHost != null)
			_sourcePresentationHost.ActiveScreenChanged -= SourcePresentationActiveScreenChanged;
		_sourcePresentationHost = null;
	}

	// Keep activity on the UI owner; source events may be raised by a collector thread.
	private void SourcePresentationReady(object sender, EventArgs args) => TrackSourcePresentation();

	private void SourcePresentationActiveScreenChanged(ApplicationScreen screen) => UpdateSourcePresentation();

	private void SourcePresentationVisibleChanged(object sender, EventArgs args) => UpdateSourcePresentation();

	private void SourcePresentationDisposed(object sender, EventArgs args) => ReleaseDataSourceNotifications();

	private void TrackSourcePresentation() {
		if (ObservedSource == null)
			return;
		foreach (var ancestor in _sourcePresentationAncestors)
			ancestor.ParentChanged -= SourcePresentationReady;
		_sourcePresentationAncestors.Clear();
		ApplicationScreen screen = null;
		for (Control control = this; control != null; control = control.Parent) {
			_sourcePresentationAncestors.Add(control);
			control.ParentChanged += SourcePresentationReady;
			if (screen == null && control is ApplicationScreen candidate)
				screen = candidate;
		}
		if (!ReferenceEquals(screen, _sourcePresentationScreen)) {
			ReleaseSourcePresentationScreen();
			_sourcePresentationScreen = screen;
			if (screen != null) {
				screen.ScreenDisplayed += SourcePresentationReady;
				screen.ScreenDestroyed += SourcePresentationDisposed;
			}
		}
		if (!ReferenceEquals(_sourcePresentationHost, screen?.Host)) {
			if (_sourcePresentationHost != null)
				_sourcePresentationHost.ActiveScreenChanged -= SourcePresentationActiveScreenChanged;
			_sourcePresentationHost = screen?.Host;
			if (_sourcePresentationHost != null)
				_sourcePresentationHost.ActiveScreenChanged += SourcePresentationActiveScreenChanged;
		}
		UpdateSourcePresentation();
	}

	private void UpdateSourcePresentation() {
		var presented = Visible && (_sourcePresentationHost == null || ReferenceEquals(_sourcePresentationHost.ActiveScreen, _sourcePresentationScreen));
		bool active;
		using (_sourceNotificationScope.EnterWriteScope())
			active = _sourcePresentationActive = _observedSource != null && presented;
		if (active)
			QueueDataSourceNotification();
	}

	private void ReleaseSourcePresentationScreen() {
		if (_sourcePresentationScreen == null)
			return;
		_sourcePresentationScreen.ScreenDisplayed -= SourcePresentationReady;
		_sourcePresentationScreen.ScreenDestroyed -= SourcePresentationDisposed;
		_sourcePresentationScreen = null;
	}

	// An explicit refresh may join a quiet read; only notification-only work defers while inactive.
	private bool DeferInactiveSourceRefresh() {
		if (!_sourceNotificationOnlyRefresh)
			return false;
		using (_sourceNotificationScope.EnterWriteScope()) {
			if (_observedSource == null || _sourcePresentationActive)
				return false;
			_pendingSourceNotification = true;
			return true;
		}
	}

	private void QueueDataSourceNotification() {
		// Runs on the UI or the source's thread
		IDataSource<object> source;
		using (_sourceNotificationScope.EnterReadScope()) {
			if (_observedSource == null || !_sourcePresentationActive || !_pendingSourceNotification)
				return;
			source = _observedSource;
		}
		if (IsDisposed || Disposing || !IsHandleCreated)
			return;
		// The callback captures its failures; source events do not each retain a waiter for a continuously active drain.
		_ = _sourceNotificationThrottle.ExecuteAsync(() => PresentSourceNotificationAsync(source));
	}

	private async Task PresentSourceNotificationAsync(IDataSource<object> source) {
		var dispatchError = await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => this.InvokeAsyncEx(async _ => {
			if (!CanPresentSourceNotification)
				return;
			using (_sourceNotificationScope.EnterWriteScope()) {
				if (!ReferenceEquals(source, _observedSource) || !_pendingSourceNotification)
					return;
				_pendingSourceNotification = false;
			}
			var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => RequestGridRefresh(true));
			if (error is OperationCanceledException && (IsDisposed || Disposing || !ReferenceEquals(source, ObservedSource)))
				return;
			if (error != null)
				ReportSourcePresentationFailure(error, ResolveSettingsLogger());
		})).ConfigureAwait(false);
		// Handle destruction can race a queued notification. Keep the dirty state for HandleCreated replay.
		if (dispatchError != null && dispatchError is not InvalidOperationException)
			ReportSourcePresentationFailure(dispatchError, null);
	}

	private static void ReportSourcePresentationFailure(Exception error, ILogger logger)
		=> Tools.Exceptions.ExecuteIgnoringException(() => (logger ?? SystemLog.Logger).Exception(error, "Could not present changed grid data."));

	private ActionScope EnterSourceNotificationEdit() {
		_sourceNotificationEdits++;
		return Tools.Scope.ExecuteOnDispose(() => {
			_sourceNotificationEdits--;
			QueueDataSourceNotification();
		});
	}
}
