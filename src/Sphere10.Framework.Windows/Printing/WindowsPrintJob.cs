// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Printing;

/// <summary>A print job, as the print spooler described it when it was read.</summary>
public sealed record WindowsPrintJob {
	/// <summary>The job's number, which is unique on its printer.</summary>
	public uint Id { get; init; }

	/// <summary>The printer it waits for.</summary>
	public string PrinterName { get; init; } = string.Empty;

	/// <summary>The document's name.</summary>
	public string Document { get; init; } = string.Empty;

	/// <summary>Who printed it.</summary>
	public string UserName { get; init; } = string.Empty;

	/// <summary>The computer it was printed from.</summary>
	public string MachineName { get; init; } = string.Empty;

	/// <summary>Its state.</summary>
	public PrintJobStatus Status { get; init; }

	/// <summary>The driver's own words for its state, or empty.</summary>
	public string StatusText { get; init; } = string.Empty;

	/// <summary>Its place in the queue.</summary>
	public int Position { get; init; }

	/// <summary>How many pages it has, or zero when that is not known.</summary>
	public int TotalPages { get; init; }

	/// <summary>How many pages have been printed.</summary>
	public int PagesPrinted { get; init; }

	/// <summary>How many bytes it takes in the spool folder.</summary>
	public long Size { get; init; }

	/// <summary>When it was printed, or null when the spooler's time is not a time.</summary>
	public DateTime? SubmittedUtc { get; init; }
}
