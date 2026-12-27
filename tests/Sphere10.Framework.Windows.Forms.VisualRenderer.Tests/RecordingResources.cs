// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>A provider over a dictionary that records every path it is asked for.</summary>
internal sealed class RecordingResources : IVisualResourceProvider {
	private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);
	private readonly SynchronizedList<string> _asked = new();

	/// <summary>Whether a path the dictionary does not hold is answered with one byte.</summary>
	public bool AnswerAll { get; init; }

	/// <summary>The paths asked for, in order.</summary>
	public string[] Asked {
		get {
			// The view asks on worker threads
			using (_asked.EnterReadScope())
				return _asked.ToArray();
		}
	}

	/// <summary>The bytes of a file.</summary>
	public byte[] this[string path] {
		set => _files[path] = value;
	}

	/// <inheritdoc />
	public bool TryGetResource(string relativePath, out ReadOnlyMemory<byte> content) {
		// The question is recorded before it is answered
		_asked.Add(relativePath);
		if (_files.TryGetValue(relativePath, out var bytes)) {
			content = bytes;
			return true;
		}
		content = AnswerAll ? new byte[] { 0 } : default;
		return AnswerAll;
	}
}
