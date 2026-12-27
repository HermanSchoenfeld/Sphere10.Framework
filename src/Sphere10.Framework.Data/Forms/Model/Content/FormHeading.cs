// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Data.Forms;

/// <summary>A heading, the element <c>&lt;Heading&gt;</c>.</summary>
[XmlRoot("Heading")]
public sealed record FormHeading : FormTextBlock {

	/// <summary>The level of the heading, from 1.</summary>
	[XmlAttribute("level"), DefaultValue(1), JsonProperty("level", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Level { get; init; } = 1;

	/// <summary>Whether the blocks under the heading fold away, which markup alone writes.</summary>
	[XmlAttribute("toggleable"), DefaultValue(false)]
	public bool Toggleable { get; init; }

	/// <summary>Whether a heading that folds starts open, which markup alone writes.</summary>
	[XmlAttribute("open"), DefaultValue(false)]
	public bool Open { get; init; }
}
