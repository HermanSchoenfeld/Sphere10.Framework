// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Sphere10.Framework.Application.UI;

/// <summary>
/// What one screen is doing, and what its status line says. The screen enters each command it runs (<see cref="EnterAction"/>) and each
/// piece of background work, such as a scan or a capture (<see cref="EnterBackgroundWork"/>), and disposes the returned scope when the
/// work ends. The screen is working while any scope lasts. Work that lasts longer than <see cref="IndicatorDelay"/> shows
/// <see cref="Message"/> in the screen host's loading indicator until it ends, so quick work does not flicker the indicator.
/// </summary>
/// <remarks>
/// The status line shows <see cref="StatusText"/>, what the screen shows, except while background work with a description runs: the
/// description replaces it (<see cref="DisplayedStatus"/>). Scopes nest and may end in any order. Enter work where the screen's title and
/// host may be read, on its UI thread or renderer context. Ending it, and every read, is safe from any thread. <see cref="Changed"/> is
/// raised on the thread that made the change, so a platform presents the status line by marshalling to its UI thread, as it presents the
/// loading indicator. The WinForms and Blazor <c>ApplicationScreen</c> each own one.
/// </remarks>
public class ApplicationScreenActivity : SyncDisposable {
	/// <summary>How long work lasts before the loading indicator shows it, unless the activity's <see cref="IndicatorDelay"/> is changed.</summary>
	public static readonly TimeSpan DefaultIndicatorDelay = TimeSpan.FromMilliseconds(250);

	/// <summary>Raised when the screen starts or stops work, when what the indicator or the status line shows changes, and when the status
	/// text changes. It is raised on the thread that made the change, with the change already applied.</summary>
	public event EventHandlerEx Changed;

	private readonly SynchronizedObject _lock = new();
	private readonly IApplicationScreen _screen;
	private readonly List<Work> _work = new();
	private string _statusText;
	private ILoadingIndicator _target;
	private IScope _indicator;
	private string _indicatorMessage;
	private int _generation;
	private bool _pending;
	private bool _disposed;

	/// <summary>Creates the activity of a screen. The screen's host's loading indicator shows its work, and its title names a read.</summary>
	public ApplicationScreenActivity(IApplicationScreen screen) {
		Guard.ArgumentNotNull(screen, nameof(screen));
		_screen = screen;
	}

	/// <summary>How long work lasts before the loading indicator shows it. Zero or less shows it as soon as the work starts.</summary>
	public TimeSpan IndicatorDelay { get; set; } = DefaultIndicatorDelay;

	/// <summary>Whether an action or background work is running.</summary>
	public bool IsWorking {
		get {
			using (_lock.EnterReadScope())
				return _work.Count > 0;
		}
	}

	/// <summary>How many actions are running, counting each command entered and not yet ended.</summary>
	public int ActionCount {
		get {
			using (_lock.EnterReadScope())
				return _work.Count(work => work.Action != null);
		}
	}

	/// <summary>Whether a running action keeps the screen from closing, such as one that changes the system and must finish.</summary>
	public bool BlocksClosing {
		get {
			using (_lock.EnterReadScope())
				return _work.Any(work => work.BlocksClosing);
		}
	}

	/// <summary>The most recently started action still running, or null.</summary>
	public string Action {
		get {
			using (_lock.EnterReadScope())
				return LatestAction;
		}
	}

	/// <summary>The description of the most recently started background work still running that has one, or null.</summary>
	public string Description {
		get {
			using (_lock.EnterReadScope())
				return LatestDescription;
		}
	}

	/// <summary>What the loading indicator shows while the screen works: the background work's description, else the running action
	/// ("Export Snapshot…"), else a read of the screen ("Reading Services…"). Null while the screen is not working.</summary>
	public string Message {
		get {
			using (_lock.EnterReadScope())
				return CurrentMessage;
		}
	}

	/// <summary>What the screen shows, in a sentence or a summary, for its status line.</summary>
	public string StatusText {
		get {
			using (_lock.EnterReadScope())
				return _statusText;
		}
		set {
			// Only a different text is a change.
			using (_lock.EnterWriteScope()) {
				if (_statusText == value)
					return;
				_statusText = value;
			}

			// Observers read the text already applied.
			OnChanged();
		}
	}

	/// <summary>What the status line shows now: the running background work's description, else <see cref="StatusText"/>.</summary>
	public string DisplayedStatus {
		get {
			using (_lock.EnterReadScope())
				return LatestDescription ?? _statusText;
		}
	}

	/// <summary>Marks a command the user ran as running until the returned scope is disposed.</summary>
	/// <param name="action">The command's name, which the loading indicator shows ("Export Snapshot…").</param>
	/// <param name="blocksClosing">Whether the screen must stay open until the command ends.</param>
	public IScope EnterAction(string action, bool blocksClosing = false) {
		Guard.ArgumentNotNullOrWhitespace(action, nameof(action));
		return Enter(new Work(action, null, blocksClosing));
	}

	/// <summary>Marks background work, such as a scan, a capture or a read, as running until the returned scope is disposed.</summary>
	/// <param name="description">What the work is doing, which the loading indicator shows and the status line shows in place of the
	/// status text. Without one, the indicator says the screen is being read.</param>
	public IScope EnterBackgroundWork(string description = null) => Enter(new Work(null, description, false));

	/// <summary>Raises <see cref="Changed"/>.</summary>
	protected virtual void OnChanged() => Changed?.Invoke();

	/// <summary>Hides what the activity shows in the loading indicator. Work still running ends without showing it again.</summary>
	protected override void DisposeInternal() {
		// Later scopes still count, but nothing shows again.
		IScope indicator;
		using (_lock.EnterWriteScope()) {
			_disposed = true;
			_generation++;
			_pending = false;
			indicator = _indicator;
			_indicator = null;
			_indicatorMessage = null;
		}
		indicator?.Dispose();
	}

	// The innermost action, the latest description and the indicator's message, read under a scope of the activity.
	private string LatestAction => _work.LastOrDefault(work => work.Action != null)?.Action;

	private string LatestDescription => _work.LastOrDefault(work => work.Description != null)?.Description;

	private string CurrentMessage => _work.Count == 0 ? null : LatestDescription ?? (LatestAction is { } action ? $"{action}…" : ReadMessage);

	private string ReadMessage => string.IsNullOrWhiteSpace(_work[^1].Title) ? "Working…" : $"Reading {_work[^1].Title}…";

	// Records the work with the title and indicator of the moment it started, then presents the change.
	private IScope Enter(Work work) {
		// The title and the host are read here, where the screen allows it.
		work.Title = _screen.Title;
		var target = _screen.Host?.UserInterfaceServices?.LoadingIndicator;
		using (_lock.EnterWriteScope()) {
			_work.Add(work);
			if (target != null)
				_target = target;
		}

		// The indicator follows before observers hear of the change.
		UpdateIndicator();
		OnChanged();
		return Tools.Scope.ExecuteOnDispose(() => Leave(work));
	}

	// Removes ended work once; a scope disposed again changes nothing.
	private void Leave(Work work) {
		using (_lock.EnterWriteScope())
			if (!_work.Remove(work))
				return;
		UpdateIndicator();
		OnChanged();
	}

	// Hides the indicator once the work ends, keeps its message current while it shows, and otherwise shows lasting work after the delay.
	private void UpdateIndicator() {
		// Decide under the write scope, then show or hide outside it, because the indicator raises its own change notification.
		IScope hidden = null;
		int? showNow = null;
		int? showLater = null;
		using (_lock.EnterWriteScope()) {
			if (_work.Count == 0 || _disposed) {
				_generation++;
				_pending = false;
				hidden = _indicator;
				_indicator = null;
				_indicatorMessage = null;
			} else if (_indicator != null) {
				if (_indicatorMessage != CurrentMessage)
					showNow = _generation;
			} else if (!_pending) {
				_pending = true;
				if (IndicatorDelay <= TimeSpan.Zero)
					showNow = ++_generation;
				else
					showLater = ++_generation;
			}
		}

		// Act on the decision.
		hidden?.Dispose();
		if (showNow.HasValue)
			Show(showNow.Value);
		else if (showLater.HasValue)
			_ = ShowAfterDelayAsync(showLater.Value);
	}

	// The delay resumes on a worker: the indicator is safe from any thread, and the screen's own thread may have ended meanwhile.
	private async Task ShowAfterDelayAsync(int generation) {
		await Task.Delay(IndicatorDelay).ConfigureAwait(false);
		Show(generation);
	}

	// Shows the current message, replacing what this screen showed before, until the message shown is the current one. Work that ended
	// meanwhile starts a new generation, which discards a show still in flight.
	private void Show(int generation) {
		while (true) {
			// Read what to show, unless it already shows or the work has ended.
			string message;
			ILoadingIndicator target;
			using (_lock.EnterWriteScope()) {
				if (generation != _generation || _work.Count == 0 || _disposed)
					return;
				message = CurrentMessage;
				target = _target;
				if (_indicator != null && _indicatorMessage == message) {
					_pending = false;
					return;
				}
			}

			// Show the new message before releasing the old one, so the indicator stays on between them.
			var shown = target?.Show(message);
			IScope released;
			using (_lock.EnterWriteScope()) {
				if (generation != _generation || _work.Count == 0 || _disposed) {
					released = shown;
					shown = null;
				} else {
					_pending = false;
					released = _indicator;
					_indicator = shown;
					_indicatorMessage = shown == null ? null : message;
				}
			}
			released?.Dispose();

			// A screen without a host shows nothing, and a discarded show stops here.
			if (shown == null)
				return;
		}
	}

	#region Inner Types

	/// <summary>One piece of running work, identified by reference so that two of the same name end independently.</summary>
	private sealed class Work {
		/// <summary>Records what the work is and whether the screen must stay open for it.</summary>
		public Work(string action, string description, bool blocksClosing) {
			Action = action;
			Description = description;
			BlocksClosing = blocksClosing;
		}

		/// <summary>The command's name, for an action.</summary>
		public string Action { get; }

		/// <summary>What background work is doing, when it says.</summary>
		public string Description { get; }

		/// <summary>Whether the screen must stay open until the work ends.</summary>
		public bool BlocksClosing { get; }

		/// <summary>The screen's title when the work started, which names a read.</summary>
		public string Title { get; set; }
	}

	#endregion
}
