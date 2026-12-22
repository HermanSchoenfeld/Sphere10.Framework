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
/// <summary>The chosen options of a select, a multi-select or a status.</summary>
public sealed record ChoiceValue : VisualValue {

	/// <summary>The options, in order.</summary>
	[XmlElement("Choice")]
	public Choice[] Choices { get; init; } = [];
}