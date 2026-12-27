// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>A clock that moves only when the test moves it.</summary>
internal sealed class ManualTimeProvider : TimeProvider {
	private readonly Synchronized<DateTimeOffset> _now = new(new DateTimeOffset(2026, 12, 21, 0, 0, 0, TimeSpan.Zero));

	/// <summary>The time the test has moved the clock to.</summary>
	public override DateTimeOffset GetUtcNow() => _now.Value;

	/// <summary>Moves the clock forward by <paramref name="duration"/>.</summary>
	public void Advance(TimeSpan duration) {
		// The read and the write form one step
		using (_now.EnterWriteScope())
			_now.Value += duration;
	}
}
