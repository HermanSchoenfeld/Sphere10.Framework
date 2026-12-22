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
/// <summary>One widget of a dashboard row, which shows a view.</summary>
public sealed record DatabaseDashboardWidget {

	/// <summary>The key of the view it shows.</summary>
	[XmlAttribute("view"), DefaultValue("")]
	public string View { get; init; } = "";

	/// <summary>Its share of the row, in twelfths. 0 shares the row equally.</summary>
	[XmlAttribute("width"), DefaultValue(0)]
	public int Width { get; init; }
}