// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// The checks of one kind of field. Each method has the behaviour of a field that implies nothing: every value is well formed, and
/// values compare as numbers.
/// </summary>
/// <typeparam name="TField">The kind of field.</typeparam>
public abstract class FieldCheckerBase<TField> : IFieldChecker where TField : Field {

	/// <summary>Whether a value that is not empty is one the field can hold.</summary>
	/// <param name="field">The field.</param>
	/// <param name="value">The value, which is not empty.</param>
	public virtual bool IsWellFormed(TField field, string value) => true;

	/// <summary>The host's message for a value that is not well formed, tokens unresolved, or null for the general one.</summary>
	/// <param name="field">The field.</param>
	/// <param name="messages">The host's message texts.</param>
	public virtual string GetInvalidMessage(TField field, FormMessages messages) => null;

	/// <summary>Reads a value or a rule's limit as something that compares in the order a visitor expects. A number by default.</summary>
	/// <param name="field">The field.</param>
	/// <param name="text">The value or the limit.</param>
	/// <param name="comparable">What it compares as.</param>
	public virtual bool TryGetComparable(TField field, string text, out IComparable comparable) {
		// A number is the default, because text has no order a visitor would expect.
		var parsed = decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number);
		comparable = number;
		return parsed;
	}

	/// <summary>A value or a rule's limit written as a visitor reads it. The value itself by default.</summary>
	/// <param name="field">The field.</param>
	/// <param name="text">The value or the limit.</param>
	public virtual string FormatForReading(TField field, string text) => text;

	bool IFieldChecker.IsWellFormed(Field field, string value) => IsWellFormed((TField)field, value);

	string IFieldChecker.GetInvalidMessage(Field field, FormMessages messages) => GetInvalidMessage((TField)field, messages);

	bool IFieldChecker.TryGetComparable(Field field, string text, out IComparable comparable) => TryGetComparable((TField)field, text, out comparable);

	string IFieldChecker.FormatForReading(Field field, string text) => FormatForReading((TField)field, text);
}