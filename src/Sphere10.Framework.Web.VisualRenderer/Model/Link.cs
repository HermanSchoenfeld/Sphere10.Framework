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
/// <summary>Text that links to an address.</summary>
public sealed record Link : InlineContainer {

	/// <summary>The address. An empty one names the current page.</summary>
	[XmlAttribute("url"), DefaultValue(""), JsonProperty("url", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public string Url { get; init; } = "";
}