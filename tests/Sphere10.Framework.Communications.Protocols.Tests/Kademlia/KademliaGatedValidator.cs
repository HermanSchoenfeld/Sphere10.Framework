// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading.Tasks;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// A validator that accepts every value and whose verdict on a STORE a test can hold up, so the test catches a node while it answers a request.
/// </summary>
internal sealed class KademliaGatedValidator : IKademliaValueValidator {
	private readonly Synchronized<TaskCompletionSource> _gate = new(null);
	private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);

	/// <summary>Completes when a STORE has met the gate that <see cref="Hold"/> closed.</summary>
	public Task Entered => _entered.Task;

	/// <summary>Makes every STORE from now on wait for <see cref="Release"/>.</summary>
	public void Hold() => _gate.Value = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

	/// <summary>Lets the STOREs that wait, and every later one, go on.</summary>
	public void Release() => _gate.Value?.TrySetResult();

	/// <summary>Accepts the pair, once the gate is open.</summary>
	public Result ValidateStore(KademliaContact sender, KademliaID key, byte[] value, bool isCached) {
		// The verdict waits on the calling thread while the gate is closed, which is the thread that answers the STORE
		var gate = _gate.Value;
		if (gate is not null) {
			_entered.TrySetResult();
			gate.Task.Wait();
		}
		return Result.Success;
	}

	/// <summary>Accepts the value.</summary>
	public Result ValidateFoundValue(KademliaContact source, KademliaID key, byte[] value) => Result.Success;
}
