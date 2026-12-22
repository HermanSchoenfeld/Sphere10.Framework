// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Xml.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer;
/// <summary>A date or a range of dates, mentioned in text or held by a date value.</summary>
public sealed record Date : Inline {

	/// <summary>When it starts. <see cref="DateTimeOffset.MinValue"/> when it is not set.</summary>
	[XmlAttribute("start")]
	public DateTimeOffset Start { get; init; }

	/// <summary>When it ends. <see cref="DateTimeOffset.MinValue"/> for a single date.</summary>
	[XmlAttribute("end")]
	public DateTimeOffset End { get; init; }

	/// <summary>The time zone it is shown in, or null.</summary>
	[XmlAttribute("timeZone")]
	public string TimeZone { get; init; }

	/// <summary>Whether its time of day is shown.</summary>
	[XmlAttribute("time"), DefaultValue(true)]
	public bool Time { get; init; } = true;

	/// <summary>Whether it has a start.</summary>
	[XmlIgnore]
	public bool HasStart => Start != DateTimeOffset.MinValue;

	/// <summary>Whether it has an end.</summary>
	[XmlIgnore]
	public bool HasEnd => End != DateTimeOffset.MinValue;

	public bool ShouldSerializeStart() => HasStart;

	public bool ShouldSerializeEnd() => HasEnd;
}