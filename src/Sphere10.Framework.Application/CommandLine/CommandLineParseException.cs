// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Application;

/// <summary>
/// Thrown by <c>Parse</c> for a line that <c>TryParse</c> would not read. Its message is the text for the person, and
/// <see cref="ErrorType"/> says whether the line asked for help or the version, was empty or was mistaken.
/// </summary>
public sealed class CommandLineParseException : Exception {

	/// <summary>Creates the exception for a line that was not read.</summary>
	public CommandLineParseException(CommandLineErrorType errorType, string userMessage)
		: base(userMessage) {
		ErrorType = errorType;
	}

	/// <summary>Why the line was not read.</summary>
	public CommandLineErrorType ErrorType { get; }
}
