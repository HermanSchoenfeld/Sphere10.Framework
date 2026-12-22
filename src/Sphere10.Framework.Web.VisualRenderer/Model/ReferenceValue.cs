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
/// <summary>Pages that a relation or a rollup names.</summary>
public sealed record ReferenceValue : VisualValue {

	/// <summary>Whether each page is shown on a line of its own.</summary>
	[XmlAttribute("block"), DefaultValue(false)]
	public bool Block { get; init; }

	/// <summary>The pages, in order.</summary>
	[XmlElement("Reference")]
	public Reference[] References { get; init; } = [];
}