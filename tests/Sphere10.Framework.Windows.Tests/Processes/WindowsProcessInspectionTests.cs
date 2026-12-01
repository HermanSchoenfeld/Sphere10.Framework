// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Tests;

[TestFixture, NonParallelizable]
public class WindowsProcessInspectionTests {
	[Test]
	public async Task SelfTokenAndMitigationsRetainExactIdentityAndIndependentAvailability() {
		var identity = await Task.Run(() => ProcessIdentity.Capture(Environment.ProcessId));
		using var process = WindowsProcess.Open(identity.ProcessId);
		var token = await Task.Run(() => process.GetTokenInformation());
		Assert.That(token.Process, Is.EqualTo(identity));
		using var native = WindowsIdentity.GetCurrent();
		Assert.That(token.UserSid, Is.EqualTo(native.User.Value));
		Assert.That(token.Groups.Select(group => group.Sid), Is.SupersetOf(new[] { token.PrimaryGroupSid }));
		Assert.That(token.CapturedAtUtc, Is.InRange(DateTime.UtcNow.AddSeconds(-10), DateTime.UtcNow));
		var policies = await Task.Run(() => process.GetMitigations());
		Assert.That(policies.Select(row => row.Name), Is.Unique);
		Assert.That(policies, Has.Length.EqualTo(18));
		Assert.That(policies.All(row => row.Flags.HasValue != row.Error.HasValue), Is.True);
		Assert.That(policies.Single(row => row.Name == "DEP").Permanent.HasValue, Is.EqualTo(policies.Single(row => row.Name == "DEP").Flags.HasValue));
	}

	[Test]
	public async Task ExplicitModuleHeadersUseMappedImageAndKeepOrdinaryInventoryCheap() {
		using var process = WindowsProcess.Open(Environment.ProcessId);
		var ordinary = await Task.Run(() => process.GetModules());
		Assert.That(ordinary.All(row => row.CapturedAtUtc == null && row.Machine == null), Is.True);
		var details = await Task.Run(() => process.GetModulesWithDetails());
		var native = details.First(row => row.Name.Equals("kernel32.dll", StringComparison.OrdinalIgnoreCase));
		Assert.That(native.Machine, Is.EqualTo(Environment.Is64BitProcess ? 0x8664 : 0x14c), native.Availability);
		Assert.That(native.Classification, Is.EqualTo("Native PE"), native.Availability);
		Assert.That(native.MappingType, Is.EqualTo(0x1000000));
		Assert.That(native.CapturedAtUtc, Is.Not.Null);
		Assert.That(native.Availability, Is.Empty);
	}
}
