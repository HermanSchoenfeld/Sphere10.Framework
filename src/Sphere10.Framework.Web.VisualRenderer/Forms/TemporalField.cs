// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>
/// What the date, time and date-and-time fields share. A value is stored in one of the invariant formats of its kind, which are
/// the ones a browser's own inputs post, and <see cref="Format"/> says how a read-only view shows it.
/// </summary>
public abstract class FormTemporalField : FormField {

	/// <summary>The .NET format a read-only view and a message show the value in. Null uses <see cref="DefaultFormat"/>.</summary>
	[XmlAttribute("format")]
	[JsonProperty("format", NullValueHandling = NullValueHandling.Ignore)]
	public string Format { get; set; }

	/// <summary>The invariant formats a stored value may have, the first being the one the module writes.</summary>
	public abstract string[] ValueFormats { get; }

	/// <summary>The format a value is shown in when <see cref="Format"/> is not written.</summary>
	public abstract string DefaultFormat { get; }

	/// <inheritdoc />
	public override bool IsWellFormed(string value) => TryGetComparable(value, out _);

	/// <inheritdoc />
	public override bool TryGetComparable(string text, out IComparable comparable) {
		// A value is a moment in one of the kind's own formats, and moments compare in time order.
		var parsed = DateTime.TryParseExact(text, ValueFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var moment);
		comparable = moment;
		return parsed;
	}

	/// <inheritdoc />
	public override string FormatForReading(string text)
		=> DateTime.TryParseExact(text, ValueFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var moment)
			? moment.ToString(Format ?? DefaultFormat, CultureInfo.InvariantCulture)
			: text;
}
