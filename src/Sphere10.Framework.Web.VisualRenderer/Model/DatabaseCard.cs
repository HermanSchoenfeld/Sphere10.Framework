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
/// <summary>How a board or a gallery draws its cards.</summary>
public sealed record DatabaseCard {

	/// <summary>What the card shows as its cover.</summary>
	[XmlAttribute("cover"), DefaultValue(DatabaseCardCover.None)]
	public DatabaseCardCover Cover { get; init; }

	/// <summary>The property whose files are the cover, for a cover taken from a property.</summary>
	[XmlAttribute("coverColumn")]
	public string CoverColumn { get; init; }

	/// <summary>The card's size.</summary>
	[XmlAttribute("size"), DefaultValue(DatabaseCardSize.Medium)]
	public DatabaseCardSize Size { get; init; } = DatabaseCardSize.Medium;

	/// <summary>Whether the whole cover fits the card rather than filling it.</summary>
	[XmlAttribute("fitCover"), DefaultValue(false)]
	public bool FitCover { get; init; }

	/// <summary>Whether the card leaves out the names of its properties.</summary>
	[XmlAttribute("compact"), DefaultValue(false)]
	public bool Compact { get; init; }
}