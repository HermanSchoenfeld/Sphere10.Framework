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

/// <summary>A picture, the element <c>&lt;Image&gt;</c>.</summary>
/// <remarks>Markup alone writes the members after <see cref="Alt"/>, as it does for the renderer's pictures.</remarks>
[XmlRoot("Image")]
public sealed record FormImage : FormBlock {

	/// <summary>The address of the picture.</summary>
	[XmlAttribute("url"), DefaultValue(""), JsonProperty("url", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public string Url { get; init; } = "";

	/// <summary>The text that stands for the picture.</summary>
	[XmlAttribute("alt"), DefaultValue(""), JsonProperty("alt", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public string Alt { get; init; } = "";

	/// <summary>The name of the picture's file.</summary>
	[XmlAttribute("fileName"), DefaultValue("")]
	public string FileName { get; init; } = "";

	/// <summary>The size of the picture's file, as written.</summary>
	[XmlAttribute("size")]
	public string Size { get; init; }

	/// <summary>The width of the picture in pixels, or 0 for its own.</summary>
	[XmlAttribute("width"), DefaultValue(0)]
	public int Width { get; init; }

	/// <summary>The height of the picture in pixels, or 0 for its own.</summary>
	[XmlAttribute("height"), DefaultValue(0)]
	public int Height { get; init; }

	/// <summary>The ratio of width to height, or 0 for the picture's own.</summary>
	[XmlAttribute("aspectRatio"), DefaultValue(0d)]
	public double AspectRatio { get; init; }

	/// <summary>Whether the picture keeps its scale.</summary>
	[XmlAttribute("preserveScale"), DefaultValue(false)]
	public bool PreserveScale { get; init; }

	/// <summary>Where the picture stands across the form.</summary>
	[XmlAttribute("align"), DefaultValue(FormImageAlignment.Default)]
	public FormImageAlignment Align { get; init; }

	/// <summary>How wide the picture spans.</summary>
	[XmlAttribute("span"), DefaultValue(FormImageSpan.Natural)]
	public FormImageSpan Span { get; init; }

	/// <summary>The address shown as the picture's source.</summary>
	[XmlAttribute("displaySource")]
	public string DisplaySource { get; init; }

	/// <summary>The service the picture comes from.</summary>
	[XmlAttribute("provider"), DefaultValue(FormImageProvider.None)]
	public FormImageProvider Provider { get; init; }

	/// <summary>The picture's identifier at its service.</summary>
	[XmlAttribute("providerId")]
	public string ProviderId { get; init; }

	/// <summary>The caption under the picture.</summary>
	[XmlElement("Caption")]
	public FormRichText Caption { get; init; } = new();

	/// <summary>The old name of <see cref="Url"/>, which is read and never written.</summary>
	[XmlAttribute("file"), EditorBrowsable(EditorBrowsableState.Never)]
	[JsonProperty("file")]
	public string FileAttribute { get => null; init => Url = string.IsNullOrEmpty(Url) ? value ?? "" : Url; }

	/// <summary>Whether <see cref="Caption"/> is written, which the serializer asks by this method's name.</summary>
	public bool ShouldSerializeCaption() => Caption is { IsEmpty: false };

	/// <summary>Whether <see cref="FileAttribute"/> is written: never.</summary>
	public bool ShouldSerializeFileAttribute() => false;
}
