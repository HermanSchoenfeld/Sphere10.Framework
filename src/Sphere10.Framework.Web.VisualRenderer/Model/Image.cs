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

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A picture.</summary>
public sealed record Image : Media {

	/// <summary>The picture's address written as <c>file</c>, as forms wrote their images before. An address written as <c>url</c> wins.</summary>
	[XmlAttribute("file"), EditorBrowsable(EditorBrowsableState.Never)]
	[JsonProperty("file")]
	public string FileAttribute { get => null; init => Url = string.IsNullOrEmpty(Url) ? value ?? "" : Url; }

	/// <summary>Whether <see cref="FileAttribute"/> is written, which it never is.</summary>
	public bool ShouldSerializeFileAttribute() => false;
}
