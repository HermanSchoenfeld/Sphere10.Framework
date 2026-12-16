// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;


namespace Sphere10.Framework;

public abstract class BaseDeviceHook : IDeviceHook {
	/// <summary>Guards the hook's lifecycle and the state a subclass keeps of its input. Its scopes are recursive.</summary>
	protected readonly SynchronizedObject _syncObject;

	public BaseDeviceHook() {
		_syncObject = new SynchronizedObject();
		ProcessAsyncronously = true;
		Status = DeviceHookStatus.Uninstalled;
		Disposed = false;
		Disposing = false;
	}

	~BaseDeviceHook() {
		Dispose(false);
	}

	public bool ProcessAsyncronously { get; set; }
	public DeviceHookStatus Status { get; protected set; }
	protected bool Disposed { get; set; }
	protected bool Disposing { get; set; }

	public abstract void InstallHook();

	public virtual void StartHook() {
		using (_syncObject.EnterWriteScope()) {
			if (Status == DeviceHookStatus.Uninstalled) {
				InstallHook();
			}
			Status = DeviceHookStatus.Active;
		}
	}

	public virtual void StopHook() {
		using (_syncObject.EnterWriteScope()) {
			if (Status != DeviceHookStatus.Uninstalled) {
				Status = DeviceHookStatus.Disabled;
			}
		}
	}

	/// <summary>Stops the hook and starts it again when <paramref name="timespan"/> has passed, unless it was started, uninstalled or disposed meanwhile.</summary>
	public virtual void DisableHook(TimeSpan timespan) {
		StopHook();
		Task.Delay(timespan).ContinueWith(_ => {
			using (_syncObject.EnterWriteScope()) {
				if (!Disposed && !Disposing && Status == DeviceHookStatus.Disabled)
					StartHook();
			}
		}, TaskScheduler.Default);
	}

	public abstract void UninstallHook();

	public virtual void Dispose() {
		Dispose(true);
		GC.SuppressFinalize(this);
	}

	/// <summary>Releases the hook without invoking public managed disposal callbacks during finalization.</summary>
	protected virtual void Dispose(bool disposing) {
		using (_syncObject.EnterWriteScope()) {
			if (Disposed)
				return;
			Disposing = true;
			try {
				StopHook();
			} finally {
				if (Status != DeviceHookStatus.Uninstalled) {
					UninstallHook();
				}
				Disposed = true;
			}
		}
	}

	protected void ContinueOutsideCriticalExecutionContext(Action action) {
		if (ProcessAsyncronously) {
			action.AsAsyncronous().Invoke();
		} else {
			action.Invoke();
		}
	}


}

