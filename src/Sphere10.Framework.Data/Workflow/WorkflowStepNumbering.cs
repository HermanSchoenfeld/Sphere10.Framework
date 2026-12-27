// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// Hands out the numbers of a workflow's steps and keeps the lookup from string label to number. One numbering serves the workflow builder
/// and every block builder beneath it.
/// </summary>
/// <remarks>
/// The first mention of a string label reserves its number, so a label can be used before the line that places it. <see cref="Seal"/>
/// ends that, after which an unknown label is an error.
/// </remarks>
internal sealed class WorkflowStepNumbering {
	private readonly Dictionary<string, int> _labels = new();
	private bool _sealed;

	/// <summary>The highest number handed out, which is also how many steps and labels have one.</summary>
	public int Count { get; private set; }

	/// <summary>The string labels mentioned so far, with their numbers.</summary>
	public IReadOnlyDictionary<string, int> Labels => _labels;

	/// <summary>Gives the next number to a step.</summary>
	public int Next() {
		Guard.Ensure(!_sealed, "The workflow is built and takes no further steps");
		return ++Count;
	}

	/// <summary>Gives the number behind a string label, reserving one at its first mention.</summary>
	public int LabelOf(string label) {
		// A label that has a number keeps it
		Guard.ArgumentNotNullOrWhitespace(label, nameof(label));
		if (_labels.TryGetValue(label, out var number))
			return number;

		// A first mention reserves the next number, which a built workflow no longer allows
		Guard.Ensure(!_sealed, $"Label '{label}' is mentioned and never placed");
		number = Next();
		_labels.Add(label, number);
		return number;
	}

	/// <summary>Stops the numbering from handing out further numbers.</summary>
	public void Seal() => _sealed = true;
}
