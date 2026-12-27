// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>
/// A validator that accepts a value only under the key its bytes hash to, as a network of content-addressed values would, and that records what it
/// was asked. A test can also make it throw.
/// </summary>
internal sealed class KademliaContentAddressValidator : IKademliaValueValidator {
	/// <summary>The STOREs the validator was asked about, in the order they came.</summary>
	public SynchronizedList<(KademliaContact Sender, KademliaID Key, byte[] Value, bool IsCached)> Stores { get; } = new();

	/// <summary>The found values the validator was asked about, in the order they came.</summary>
	public SynchronizedList<(KademliaContact Source, KademliaID Key, byte[] Value)> FoundValues { get; } = new();

	/// <summary>Whether the validator throws instead of deciding.</summary>
	public bool Throws { get; set; }

	/// <inheritdoc />
	public Result ValidateStore(KademliaContact sender, KademliaID key, byte[] value, bool isCached) {
		// The question is recorded before it is answered
		Stores.Add((sender, key, value, isCached));
		return Decide(key, value);
	}

	/// <inheritdoc />
	public Result ValidateFoundValue(KademliaContact source, KademliaID key, byte[] value) {
		// The question is recorded before it is answered
		FoundValues.Add((source, key, value));
		return Decide(key, value);
	}

	// A value belongs under the key its bytes hash to
	private Result Decide(KademliaID key, byte[] value) {
		// A test asks for the failure of the validator itself
		if (Throws)
			throw new InvalidOperationException("The validator was told to fail");
		return KademliaID.FromKey(value) == key ? Result.Success : Result.Error($"The value does not hash to {key}");
	}
}
