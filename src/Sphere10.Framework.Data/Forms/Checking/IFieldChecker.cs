// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>What a kind of field implies about its values: which are well formed, how they compare and how a visitor reads them.</summary>
public interface IFieldChecker {

	/// <summary>Whether a value that is not empty is one the field can hold.</summary>
	/// <param name="field">The field.</param>
	/// <param name="value">The value, which is not empty.</param>
	bool IsWellFormed(Field field, string value);

	/// <summary>The host's message for a value that is not well formed, tokens unresolved, or null for the general one.</summary>
	/// <param name="field">The field.</param>
	/// <param name="messages">The host's message texts.</param>
	string GetInvalidMessage(Field field, FormMessages messages);

	/// <summary>Reads a value or a rule's limit as something that compares in the order a visitor expects.</summary>
	/// <param name="field">The field.</param>
	/// <param name="text">The value or the limit.</param>
	/// <param name="comparable">What it compares as.</param>
	bool TryGetComparable(Field field, string text, out IComparable comparable);

	/// <summary>A value or a rule's limit written as a visitor reads it, such as a date in words.</summary>
	/// <param name="field">The field.</param>
	/// <param name="text">The value or the limit.</param>
	string FormatForReading(Field field, string text);
}