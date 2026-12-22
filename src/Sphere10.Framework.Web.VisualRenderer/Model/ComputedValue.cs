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
/// <summary>The value of a formula.</summary>
public sealed record ComputedValue : VisualValue {

	/// <summary>The value. Its element is one of the values of <see cref="VisualMarkup"/>.</summary>
	public VisualValue Value { get; init; } = new EmptyValue();
}