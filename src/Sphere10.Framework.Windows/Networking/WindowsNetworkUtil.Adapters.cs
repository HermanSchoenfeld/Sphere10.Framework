// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using Sphere10.Framework;
using Sphere10.Framework.Windows;
using Sphere10.Framework.Windows.Networking;

namespace Tools;

public static partial class Windows {

	public static partial class Network {
		private const uint AccessDenied = 5;
		private static readonly TimeSpan AdapterChangeTimeout = TimeSpan.FromSeconds(30);

		/// <summary>
		/// Reads the adapters that Network Connections lists, enabled or not, with whether each is enabled. A disabled adapter is absent from
		/// <see cref="CreateInterfaceDataSource"/>'s inventory, so this is where it is found to be enabled again.
		/// </summary>
		public static WindowsNetworkAdapterState[] GetAdapterStates() {
			// Only adapters with a connection name are in Network Connections; the rest are internal miniports.
			Debug.AssertNotMainThread();
			using var query = COM.CreateManagementQuery(TimeSpan.FromSeconds(5));
			var adapters = query.Read("SELECT GUID,NetConnectionID,Name,NetEnabled,PhysicalAdapter FROM Win32_NetworkAdapter WHERE NetConnectionID IS NOT NULL").ToArray();
			try {
				return adapters.Where(adapter => Guid.TryParse(Convert.ToString(adapter["GUID"]), out _))
					.Select(adapter => new WindowsNetworkAdapterState(Guid.Parse(Convert.ToString(adapter["GUID"])).ToString("B").ToUpperInvariant(), Convert.ToString(adapter["NetConnectionID"]),
						Convert.ToString(adapter["Name"]), adapter["NetEnabled"] is bool enabled && enabled, adapter["PhysicalAdapter"] is bool physical && physical))
					.ToArray();
			} finally {
				foreach (var adapter in adapters)
					adapter.Dispose();
			}
		}

		/// <summary>
		/// Enables or disables a network adapter, as Network Connections does: a disabled adapter disappears from the network until it is
		/// enabled again. This needs administrator rights.
		/// </summary>
		/// <param name="adapterId">The adapter's interface identifier, the GUID that <see cref="WindowsNetworkInterface.Id"/> reports, with or without braces.</param>
		/// <param name="enabled">True to enable the adapter, false to disable it.</param>
		/// <exception cref="InvalidOperationException">No network adapter has that identifier.</exception>
		/// <exception cref="UnauthorizedAccessException">The process is not running as administrator.</exception>
		/// <exception cref="Win32Exception">Windows refused the change.</exception>
		public static void SetAdapterEnabled(string adapterId, bool enabled) {
			// The adapter is found by its interface GUID, which Win32_NetworkAdapter reports in braces, and asked to change through WMI.
			Debug.AssertNotMainThread();
			Guard.ArgumentNotNullOrWhitespace(adapterId, nameof(adapterId));
			Guard.Argument(Guid.TryParse(adapterId, out var id), nameof(adapterId), "An adapter identifier is the interface's GUID.");
			var method = enabled ? "Enable" : "Disable";
			using var query = COM.CreateManagementQuery(TimeSpan.FromSeconds(5));
			var adapters = query.Read($"SELECT DeviceID,NetConnectionID FROM Win32_NetworkAdapter WHERE GUID = '{id:B}'").ToArray();
			try {
				var adapter = adapters.FirstOrDefault() ?? throw new InvalidOperationException($"No network adapter has the identifier {id:B}.");
				using var output = adapter.InvokeMethod(method, null, AdapterChangeTimeout);
				var code = Convert.ToUInt32(output?["ReturnValue"] ?? uint.MaxValue);
				var name = Convert.ToString(adapter["NetConnectionID"]);
				if (code == AccessDenied)
					throw new UnauthorizedAccessException($"Only an administrator can {method.ToLowerInvariant()} the adapter {name}.");
				if (code != 0)
					throw new Win32Exception(unchecked((int)code), $"Windows could not {method.ToLowerInvariant()} the adapter {name} (code {code}).");
			} finally {
				foreach (var adapter in adapters)
					adapter.Dispose();
			}
		}
	}
}
