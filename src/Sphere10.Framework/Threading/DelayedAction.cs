// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework;

public class DelayedAction {
	private readonly SynchronizedObject _threadLock;
	private readonly Action _action;
	private readonly TimeSpan _waitDuration;
	private DateTime _lastPing;
	private WaitState _waitState;

	public DelayedAction(Action action, TimeSpan durationToWaitTillExecution) {
		_threadLock = new SynchronizedObject();
		_action = action;
		_waitDuration = durationToWaitTillExecution;
		_waitState = WaitState.Idle;
	}

	public void Ping() {
		// The first ping of a quiet period starts the wait, and later ones move its end
		var startsWait = false;
		using (_threadLock.EnterWriteScope()) {
			_lastPing = DateTime.Now;
			if (_waitState == WaitState.Idle) {
				_waitState = WaitState.Waiting;
				startsWait = true;
			}
		}
		if (startsWait)
			Tools.Threads.QueueAction(ExecuteAction);
	}

	private void ExecuteAction() {
		// Sleep for what is left of the quiet period since the last ping
		var durationToSleep = TimeSpan.Zero;
		using (_threadLock.EnterReadScope()) {
			if (_lastPing.TimeElapsed() < _waitDuration) {
				durationToSleep = _waitDuration.Subtract(DateTime.Now.Subtract(_lastPing));
				if (durationToSleep.TotalMilliseconds < 0)
					durationToSleep = TimeSpan.Zero;
			}
		}

		// Run the action once the period has passed without a ping, or look again after sleeping
		if (durationToSleep == TimeSpan.Zero) {
			try {
				_action();
			} finally {
				using (_threadLock.EnterWriteScope())
					_waitState = WaitState.Idle;
			}
		} else {
			System.Threading.Thread.Sleep(durationToSleep);
			Tools.Threads.QueueAction(ExecuteAction);
		}
	}


	private enum WaitState {
		Idle,
		Waiting,
	}
}
