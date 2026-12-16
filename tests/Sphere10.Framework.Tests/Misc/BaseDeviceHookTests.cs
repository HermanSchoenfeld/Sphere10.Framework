// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class BaseDeviceHookTests {

	[Test]
	public async Task DisableHookStartsTheHookAgainWhenTheTimeIsUp() {
		using var hook = new TestHook();
		hook.StartHook();
		hook.DisableHook(TimeSpan.FromMilliseconds(50));
		Assert.That(hook.Status, Is.EqualTo(DeviceHookStatus.Disabled));
		Assert.That(await Task.WhenAny(hook.Restarted, Task.Delay(TimeSpan.FromSeconds(10))), Is.SameAs(hook.Restarted), "The hook was not started again");
		Assert.That(hook.Status, Is.EqualTo(DeviceHookStatus.Active));
	}

	[Test]
	public async Task DisableHookDoesNotStartADisposedHook() {
		var hook = new TestHook();
		hook.StartHook();
		hook.DisableHook(TimeSpan.FromMilliseconds(50));
		hook.Dispose();
		await Task.Delay(500);
		Assert.That(hook.Restarted.IsCompleted, Is.False);
		Assert.That(hook.Status, Is.EqualTo(DeviceHookStatus.Uninstalled));
	}

	private sealed class TestHook : BaseDeviceHook {
		private readonly TaskCompletionSource _restarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
		private int _starts;

		public Task Restarted => _restarted.Task;

		public override void InstallHook() {
		}

		public override void StartHook() {
			using (_syncObject.EnterWriteScope()) {
				base.StartHook();
				if (++_starts == 2)
					_restarted.TrySetResult();
			}
		}

		public override void UninstallHook() => Status = DeviceHookStatus.Uninstalled;
	}
}
