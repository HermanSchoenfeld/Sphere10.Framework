// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Sphere10.Framework.Application;

/// <summary>The running processes as a read-only, searchable and sortable list data source over the BCL <see cref="Process"/> type; loading fetches them.</summary>
public class ProcessDataSource : ListDataSource<Process> {
	private const string UnavailablePriority = "N/A";

	public override DataSourceCapabilities Capabilities => DataSourceCapabilities.CanRead | DataSourceCapabilities.CanSearch | DataSourceCapabilities.CanSort | DataSourceCapabilities.CanPage | DataSourceCapabilities.CanNotify;

	public override DataSourceItems<Process> ReadRange(string searchTerm, int pageLength, int page, string sortProperty, SortDirection sortDirection) {
		Debug.AssertNotMainThread();
		var query = List.AsEnumerable();
		if (!string.IsNullOrEmpty(searchTerm)) {
			query = query.Where(p =>
				p.ProcessName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
				p.Id.ToString().Contains(searchTerm));
		}
		query = (sortProperty, sortDirection) switch {
			(Columns.ProcessId, SortDirection.Ascending) => query.OrderBy(p => p.Id),
			(Columns.ProcessId, SortDirection.Descending) => query.OrderByDescending(p => p.Id),
			(Columns.Name, SortDirection.Ascending) => query.OrderBy(p => p.ProcessName, StringComparer.OrdinalIgnoreCase),
			(Columns.Name, SortDirection.Descending) => query.OrderByDescending(p => p.ProcessName, StringComparer.OrdinalIgnoreCase),
			(Columns.MemoryMB, SortDirection.Ascending) => query.OrderBy(p => p.WorkingSet64),
			(Columns.MemoryMB, SortDirection.Descending) => query.OrderByDescending(p => p.WorkingSet64),
			(Columns.ThreadCount, SortDirection.Ascending) => query.OrderBy(p => Tools.Exceptions.TryOrDefault(() => p.Threads.Count, 0)),
			(Columns.ThreadCount, SortDirection.Descending) => query.OrderByDescending(p => Tools.Exceptions.TryOrDefault(() => p.Threads.Count, 0)),
			(Columns.Priority, SortDirection.Ascending) => query.OrderBy(p => Tools.Exceptions.TryOrDefault(() => p.PriorityClass.ToString(), UnavailablePriority), StringComparer.OrdinalIgnoreCase),
			(Columns.Priority, SortDirection.Descending) => query.OrderByDescending(p => Tools.Exceptions.TryOrDefault(() => p.PriorityClass.ToString(), UnavailablePriority), StringComparer.OrdinalIgnoreCase),
			(Columns.Responding, SortDirection.Ascending) => query.OrderBy(p => Tools.Exceptions.TryOrDefault(() => p.Responding, false)),
			(Columns.Responding, SortDirection.Descending) => query.OrderByDescending(p => Tools.Exceptions.TryOrDefault(() => p.Responding, false)),
			_ => query.OrderBy(p => p.Id),
		};
		var totalItems = query.Count();
		if (pageLength * page > totalItems)
			page = Math.Max(0, (int)Math.Ceiling(totalItems / (decimal)pageLength) - 1);
		return new DataSourceItems<Process> {
			Items = query.Skip(pageLength * page).Take(pageLength).ToArray(),
			Page = page,
			TotalCount = totalItems
		};
	}

	protected override IEnumerable<Process> Fetch() => Process.GetProcesses();

	#region Inner Types

	/// <summary>
	/// The sort names <see cref="ReadRange"/> accepts. They are not properties of <see cref="Process"/>, so a grid column passes one of these
	/// as its sort name; any other name sorts by process ID.
	/// </summary>
	public static class Columns {
		public const string ProcessId = "PID";
		public const string Name = "Name";
		public const string MemoryMB = "MemoryMB";
		public const string ThreadCount = "ThreadCount";
		public const string Priority = "Priority";
		public const string Responding = "Responding";
	}

	#endregion
}
