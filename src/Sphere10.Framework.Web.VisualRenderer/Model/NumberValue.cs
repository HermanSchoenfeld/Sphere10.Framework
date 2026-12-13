// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

public sealed record NumberValue : VisualValue {
	public double? Number { get; init; }

	/// <summary>
	/// The number as its source writes it, such as <c>$1,250.00</c> or <c>15%</c>, or null for a number that is written plainly. A chart
	/// and a sum still take <see cref="Number"/>.
	/// </summary>
	public string Text { get; init; }
}
