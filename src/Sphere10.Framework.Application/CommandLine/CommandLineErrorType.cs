// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Application;

/// <summary>Why a command line was not read into its commands, as <c>TryParse</c> reports it beside the message for the person.</summary>
public enum CommandLineErrorType {

	/// <summary>The line was read into its root and the commands it names.</summary>
	None,

	/// <summary>The line asked for the help of the root or of a command.</summary>
	Help,

	/// <summary>The line asked for the product's version.</summary>
	Version,

	/// <summary>The line was empty, and the class needs more than nothing.</summary>
	Empty,

	/// <summary>The line could not be read, because of the mistakes the message lists.</summary>
	Invalid
}
