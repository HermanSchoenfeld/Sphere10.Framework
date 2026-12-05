// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Application;

/// <summary>How many args of one <see cref="CommandLineArgAttribute.Group"/> a line must give, as an <see cref="CommandLineArgGroupAttribute"/> declares it.</summary>
public enum CommandLineArgGroupPolicy {

	/// <summary>At least one arg of the group. A group that no <see cref="CommandLineArgGroupAttribute"/> declares has this policy.</summary>
	AtLeastOne,

	/// <summary>No more than one arg of the group.</summary>
	AtMostOne,

	/// <summary>Exactly one arg of the group, for example one of several commands.</summary>
	ExactlyOne
}
