// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Windows.Security;
using Sphere10.Framework.Windows;
using Sphere10.Framework;

namespace Tools;

public static partial class Windows {

	/// <summary>Reusable Windows computer identity, firmware and installed hardware queries.</summary>
	public static class Computer {
		public static int LogicalProcessorCount => WindowsSystemInformation.LogicalProcessorCount;

		public static WindowsSystemCounters GetSystemCounters() => WindowsSystemInformation.GetCounters();

		public static WindowsComputerInfo Query(Action checkpoint = null) => WindowsComputer.Query(checkpoint);

		public static WindowsSystemProductInfo[] GetSystemProducts(Action checkpoint = null) => WindowsComputer.GetSystemProducts(checkpoint);

		public static WindowsBiosInfo[] GetBios(Action checkpoint = null) => WindowsComputer.GetBios(checkpoint);

		public static WindowsBaseboardInfo[] GetBaseboards(Action checkpoint = null) => WindowsComputer.GetBaseboards(checkpoint);

		public static WindowsProcessorInfo[] GetProcessors(Action checkpoint = null) => WindowsComputer.GetProcessors(checkpoint);

		public static WindowsOperatingSystemInfo[] GetOperatingSystems(Action checkpoint = null) => WindowsComputer.GetOperatingSystems(checkpoint);

		public static WindowsMemoryModuleInfo[] GetMemoryModules(Action checkpoint = null) => WindowsComputer.GetMemoryModules(checkpoint);

		public static WindowsMemoryArrayInfo[] GetMemoryArrays(Action checkpoint = null) => WindowsComputer.GetMemoryArrays(checkpoint);

		public static WindowsEnclosureInfo[] GetEnclosures(Action checkpoint = null) => WindowsComputer.GetEnclosures(checkpoint);

		public static WindowsVideoControllerInfo[] GetVideoControllers(Action checkpoint = null) => WindowsComputer.GetVideoControllers(checkpoint);

		public static WindowsPlugAndPlayDeviceInfo[] GetDevices(Action checkpoint = null) => WindowsComputer.GetDevices(checkpoint);

		public static WindowsMonitorInfo[] GetMonitors(Action checkpoint = null) => WindowsComputer.GetMonitors(checkpoint);

		public static WindowsPrinterInfo[] GetPrinters(Action checkpoint = null) => WindowsComputer.GetPrinters(checkpoint);

		public static void Rename(string expectedCurrentName, string newName, Action checkpoint = null)
			=> WindowsComputer.Rename(expectedCurrentName, newName, checkpoint);

		public static WindowsPowerCapabilities GetPowerCapabilities() => new(WinAPI.POWRPROF.IsPwrSuspendAllowed(), WinAPI.POWRPROF.IsPwrHibernateAllowed(), WinAPI.POWRPROF.IsPwrShutdownAllowed());

		/// <summary>Requests power-off. Acceptance does not guarantee completion; the interactive user or another application may veto shutdown.</summary>
		public static void Shutdown(uint reason, bool forceIfHung = false) => RequestShutdown(8, reason, forceIfHung);

		public static void Restart(uint reason, bool forceIfHung = false) => RequestShutdown(2, reason, forceIfHung);

		public static void Logoff(bool forceIfHung = false) {
			if (!WinAPI.USER32.ExitWindowsEx(forceIfHung ? 0x10U : 0, 0))
				throw new Win32Exception(Marshal.GetLastWin32Error());
		}

		public static void Lock() {
			if (!WinAPI.USER32.LockWorkStation())
				throw new Win32Exception(Marshal.GetLastWin32Error());
		}

		public static void Sleep(bool disableWakeEvents = false) => Suspend(false, disableWakeEvents);

		public static void Hibernate(bool disableWakeEvents = false) => Suspend(true, disableWakeEvents);

		private static void RequestShutdown(uint flags, uint reason, bool forceIfHung) {
			Guard.Argument(reason != 0, nameof(reason), "Supply a Windows shutdown reason code.");
			using var privilege = new TokenPrivilegeScope(new[] { "SeShutdownPrivilege" });
			if (!WinAPI.USER32.ExitWindowsEx(flags | (forceIfHung ? 0x10U : 0), reason))
				throw new Win32Exception(Marshal.GetLastWin32Error());
		}

		private static void Suspend(bool hibernate, bool disableWakeEvents) {
			using var privilege = new TokenPrivilegeScope(new[] { "SeShutdownPrivilege" });
			if (!WinAPI.POWRPROF.SetSuspendState(hibernate, false, disableWakeEvents))
				throw new Win32Exception(Marshal.GetLastWin32Error());
		}
	}
}
