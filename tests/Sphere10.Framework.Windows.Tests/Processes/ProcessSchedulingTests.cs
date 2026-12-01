// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Tests;

[TestFixture]
[NonParallelizable]
public class ProcessSchedulingTests {
	[Test]
	public async Task OwnedProcessMetadataAndSchedulingRemainBoundToItsCreationTime() {
		using var child = StartOwnedProcess();
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => { if (!child.HasExited) child.Kill(); child.WaitForExit(5000); });
		var identity = ProcessIdentity.Capture(child.Id);
		using var process = WindowsProcess.Open(child.Id);
		var metadata = await Task.Run(() => process.ReadMetadata());
		Assert.That(metadata.Identity, Is.EqualTo(identity));
		Assert.That(metadata.Architecture, Is.Not.Empty);
		Assert.That(metadata.UserSid, Does.StartWith("S-1-"));
		Assert.That(metadata.IntegritySid, Does.StartWith("S-1-16-"));
		Assert.That(metadata.Mitigations.Select(policy => policy.Name), Is.EquivalentTo(new[] {
			"DEP", "ASLR", "Dynamic Code", "Strict Handles", "System Calls", "Extension Points", "Control Flow Guard",
			"Binary Signatures", "Fonts", "Image Loading", "System Call Filter", "Payload Restrictions", "Child Processes",
			"Side Channels", "User Shadow Stack", "Redirection Trust", "User Pointer Authentication", "SEHOP"
		}));
		Assert.That(metadata.Mitigations.All(policy => policy.Flags.HasValue || policy.Error.HasValue), Is.True);
		var original = await Task.Run(() => ProcessSchedulingService.Read(identity));
		Assert.That(original.AffinityMask, Is.GreaterThan(0));
		Assert.That(original.AvailableCpuSets, Is.Not.Empty);
		Assert.That(original.CpuSetAvailability, Is.Empty);
		var oneProcessor = original.AffinityMask.Value & (~original.AffinityMask.Value + 1);
		await Task.Run(() => ProcessSchedulingService.SetAffinity(identity, oneProcessor));
		Assert.That((await Task.Run(() => ProcessSchedulingService.Read(identity))).AffinityMask, Is.EqualTo(oneProcessor));
		await Task.Run(() => ProcessSchedulingService.SetAffinity(identity, original.AffinityMask.Value));
		var cpu = original.AvailableCpuSets.First(set => !set.Allocated || set.AllocatedToTargetProcess);
		await Task.Run(() => ProcessSchedulingService.SetDefaultCpuSets(identity, new[] { cpu.Id }));
		Assert.That((await Task.Run(() => ProcessSchedulingService.Read(identity))).DefaultCpuSetIds, Is.EqualTo(new[] { cpu.Id }));
		await Task.Run(() => ProcessSchedulingService.SetDefaultCpuSets(identity, original.DefaultCpuSetIds));
		await Assert.ThatAsync(() => Task.Run(() => ProcessSchedulingService.SetAffinity(identity, 0)), Throws.InstanceOf<ArgumentException>());
		await Assert.ThatAsync(() => Task.Run(() =>
			ProcessSchedulingService.SetDefaultCpuSets(identity, new[] { uint.MaxValue })), Throws.InstanceOf<ArgumentException>());
		var stale = identity with { StartTimeUtc = identity.StartTimeUtc.Value.AddTicks(1) };
		await Assert.ThatAsync(() => Task.Run(() => ProcessSchedulingService.SetAffinity(stale, oneProcessor)), Throws.TypeOf<InvalidOperationException>());
		await Assert.ThatAsync(() => Task.Run(() => ProcessSchedulingService.SetDefaultCpuSets(stale, Array.Empty<uint>())), Throws.TypeOf<InvalidOperationException>());
	}

	[Test]
	public async Task PrecancelledSchedulingActionsNeverDispatch() {
		using var canceled = new CancellationTokenSource();
		canceled.Cancel();
		var identity = new ProcessIdentity(Environment.ProcessId, null);
		await Assert.ThatAsync(() => Task.Run(() => ProcessSchedulingService.SetAffinity(identity, 1, canceled.Token.ThrowIfCancellationRequested),
			canceled.Token), Throws.InstanceOf<OperationCanceledException>());
		await Assert.ThatAsync(() => Task.Run(() => ProcessSchedulingService.SetDefaultCpuSets(identity, Array.Empty<uint>(), canceled.Token.ThrowIfCancellationRequested), canceled.Token), Throws.InstanceOf<OperationCanceledException>());
	}

	private static Process StartOwnedProcess() {
		return Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe"), "/d /q") {
			UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
		});
	}
}
