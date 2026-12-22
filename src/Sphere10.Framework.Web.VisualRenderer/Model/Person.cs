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
/// <summary>A person, mentioned in text or held by a people value. The element's text is the person's name.</summary>
public sealed record Person : Inline {

	/// <summary>The person's name.</summary>
	[XmlText]
	public string Name { get; init; } = "";

	/// <summary>The person's email address, or null.</summary>
	[XmlAttribute("email")]
	public string Email { get; init; }
}