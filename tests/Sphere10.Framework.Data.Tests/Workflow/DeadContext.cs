// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading;
using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>
/// A synchronization context that counts what is posted to it and runs none of it, like that of a user interface whose thread blocks. Code
/// that wants to continue on it never does.
/// </summary>
internal sealed class DeadContext : SynchronizationContext {
	private int _posted;

	/// <summary>How many continuations wanted to run on the context.</summary>
	public int Posted => _posted;

	/// <inheritdoc />
	public override void Post(SendOrPostCallback d, object state)
		=> Interlocked.Increment(ref _posted);
}
