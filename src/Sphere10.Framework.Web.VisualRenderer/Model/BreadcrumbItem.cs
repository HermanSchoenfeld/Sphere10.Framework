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
/// <summary>One step of a <see cref="Breadcrumb"/>. Its text is the step's title.</summary>
public sealed record BreadcrumbItem {

	/// <summary>The step's title.</summary>
	[XmlText]
	public string Label { get; init; } = "";

	/// <summary>The address of the step, or null.</summary>
	[XmlAttribute("url")]
	public string Url { get; init; }

	/// <summary>The step's icon: an emoji or the address of a picture.</summary>
	[XmlAttribute("icon")]
	public string Icon { get; init; }

	/// <summary>Whether the step is the current page.</summary>
	[XmlAttribute("current"), DefaultValue(false)]
	public bool Current { get; init; }

	/// <summary>Whether the step can be reached.</summary>
	[XmlAttribute("available"), DefaultValue(true)]
	public bool Available { get; init; } = true;
}