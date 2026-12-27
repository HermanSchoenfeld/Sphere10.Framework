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

/// <summary>The checks of a field of dates or times: a value is a moment in one of the kind's formats, and moments compare in time order.</summary>
/// <typeparam name="TField">The kind of field.</typeparam>
public abstract class TemporalFieldCheckerBase<TField> : FieldCheckerBase<TField> where TField : TemporalField {

	/// <summary>The invariant formats a value may be written in, the one a page writes first.</summary>
	public abstract string[] ValueFormats { get; }

	/// <summary>The format a visitor reads a value in when the field names none.</summary>
	public abstract string DefaultFormat { get; }

	/// <inheritdoc />
	public override bool IsWellFormed(TField field, string value) => TryGetComparable(field, value, out _);

	/// <inheritdoc />
	public override bool TryGetComparable(TField field, string text, out IComparable comparable) {
		var parsed = DateTime.TryParseExact(text, ValueFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var moment);
		comparable = moment;
		return parsed;
	}

	/// <inheritdoc />
	public override string FormatForReading(TField field, string text)
		=> DateTime.TryParseExact(text, ValueFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var moment)
			? moment.ToString(field.Format ?? DefaultFormat, CultureInfo.InvariantCulture)
			: text;
}