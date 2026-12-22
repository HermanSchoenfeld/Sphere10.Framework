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
/// <summary>An address, a phone number or an email address, shown as a link.</summary>
public sealed record LinkValue : VisualValue {

	/// <summary>The address, or null to show the label alone.</summary>
	[XmlAttribute("url")]
	public string Url { get; init; }

	/// <summary>What is shown.</summary>
	[XmlText]
	public string Label { get; init; } = "";
}