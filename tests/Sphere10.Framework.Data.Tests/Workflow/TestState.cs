// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>The state the test workflows share: a log of what ran, and the values their conditions and delays read.</summary>
public class TestState {

	/// <summary>What the steps wrote, in the order they ran.</summary>
	public List<string> Log { get; set; } = new();

	/// <summary>A counter for loops and repeated steps.</summary>
	public int Count { get; set; }

	/// <summary>A flag for conditions.</summary>
	public bool Active { get; set; }

	/// <summary>How long a delay sleeps.</summary>
	public TimeSpan Wait { get; set; }
}
