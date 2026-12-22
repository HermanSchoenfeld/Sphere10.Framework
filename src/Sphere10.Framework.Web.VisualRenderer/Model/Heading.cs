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
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.VisualRenderer;
/// <summary>A heading of level one to four. A toggleable heading folds the blocks it holds.</summary>
public sealed record Heading : TextBlock {

	/// <summary>The level, from 1 to 4.</summary>
	[XmlAttribute("level"), DefaultValue(1), JsonProperty("level", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Level { get; init; } = 1;

	/// <summary>Whether the heading folds the blocks it holds.</summary>
	[XmlAttribute("toggleable"), DefaultValue(false)]
	public bool Toggleable { get; init; }

	/// <summary>Whether a toggleable heading starts open.</summary>
	[XmlAttribute("open"), DefaultValue(false)]
	public bool Open { get; init; }
}