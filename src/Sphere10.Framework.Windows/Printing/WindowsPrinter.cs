// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Printing;

/// <summary>A printer of this computer or one the user is connected to, as the print spooler described it when it was read.</summary>
public sealed record WindowsPrinter {
	/// <summary>The printer's name, which its commands and jobs use.</summary>
	public string Name { get; init; } = string.Empty;

	/// <summary>The print server of a connected network printer, or empty for a printer of this computer.</summary>
	public string ServerName { get; init; } = string.Empty;

	/// <summary>The name it is shared under, or empty.</summary>
	public string ShareName { get; init; } = string.Empty;

	/// <summary>The port or ports it prints to.</summary>
	public string PortName { get; init; } = string.Empty;

	/// <summary>The driver's name.</summary>
	public string DriverName { get; init; } = string.Empty;

	/// <summary>The comment of its properties.</summary>
	public string Comment { get; init; } = string.Empty;

	/// <summary>The location of its properties.</summary>
	public string Location { get; init; } = string.Empty;

	/// <summary>What it reports about itself.</summary>
	public PrinterStatus Status { get; init; }

	/// <summary>How it is set up.</summary>
	public PrinterAttributes Attributes { get; init; }

	/// <summary>How many jobs wait for it.</summary>
	public int JobCount { get; init; }

	/// <summary>Whether it is the user's default printer.</summary>
	public bool IsDefault { get; init; }
}
