// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.VisualRenderer;

internal static class VisualFormatting {

	public static string Color(Color color) {
		var name = color.ToString();
		return name.EndsWith("Background", StringComparison.Ordinal)
			? name[..^10].ToLowerInvariant() + "-background"
			: name.ToLowerInvariant();
	}

	public static string Date(Date date) {
		if (date is null || !date.HasStart && !date.HasEnd)
			return "";
		var formatValue = date.Time ? "yyyy-MM-dd HH:mm zzz" : "yyyy-MM-dd";
		string Format(bool has, DateTimeOffset value) => has ? value.ToString(formatValue, System.Globalization.CultureInfo.InvariantCulture) : "Empty";
		return !date.HasEnd ? Format(date.HasStart, date.Start) : Format(date.HasStart, date.Start) + " - " + Format(true, date.End);
	}

	/// <summary>
	/// Whether an icon is the address of a picture rather than an emoji. An address has a slash, a dot or a colon, which no emoji has.
	/// </summary>
	/// <param name="icon">The icon, or null.</param>
	public static bool IsImageIcon(string icon)
		=> !string.IsNullOrEmpty(icon) && icon.IndexOfAny(['/', '.', ':']) >= 0;

	/// <summary>Returns a date as a token value: null for a date that is not set, so that a template writes nothing for it.</summary>
	/// <param name="date">The date.</param>
	public static DateTimeOffset? Token(DateTimeOffset date)
		=> date == DateTimeOffset.MinValue ? null : date;

	/// <summary>Returns a number, or null for <see cref="double.NaN"/>, which stands for a number that is missing.</summary>
	/// <param name="value">The number.</param>
	public static double? Number(double value)
		=> double.IsNaN(value) ? null : value;
}
