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
/// <summary>The way from the top of a site to the current page.</summary>
public sealed record Breadcrumb : Block {

	/// <summary>The steps, from the top down.</summary>
	[XmlElement("BreadcrumbItem")]
	public BreadcrumbItem[] Items { get; init; } = [];
}