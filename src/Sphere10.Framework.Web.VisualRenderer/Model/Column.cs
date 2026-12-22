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

/// <summary>One column of <see cref="Columns"/>.</summary>
public sealed record Column : Container {

	/// <summary>
	/// The column's weight in the row's width, against the weights of the other columns: Local Notion writes fractions of 1, and a form
	/// may write <c>2</c> and <c>1</c>. 0 shares the width equally.
	/// </summary>
	[XmlAttribute("width"), DefaultValue(0d)]
	[JsonProperty("width", Order = -10, DefaultValueHandling = DefaultValueHandling.Ignore)]
	public double Width { get; init; }
}