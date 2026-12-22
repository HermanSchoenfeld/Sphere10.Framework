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
/// <summary>One cell of a <see cref="TableRow"/>, holding text.</summary>
public sealed record TableCell : Block {

	/// <summary>The text: strings and <see cref="Inline"/> elements, in order.</summary>
	public object[] Content { get; init; } = [];
}