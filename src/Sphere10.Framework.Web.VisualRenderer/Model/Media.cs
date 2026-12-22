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
/// <summary>A picture, a video, a sound, a PDF, a file or an embedded page, with the size and place its author gave it.</summary>
public abstract record Media : Block {

	/// <summary>The address of the media.</summary>
	[XmlAttribute("url"), DefaultValue(""), JsonProperty("url", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public string Url { get; init; } = "";

	/// <summary>The text that stands for the media when it cannot be seen.</summary>
	[XmlAttribute("alt"), DefaultValue(""), JsonProperty("alt", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public string Alt { get; init; } = "";

	/// <summary>The name of the file.</summary>
	[XmlAttribute("fileName"), DefaultValue("")]
	public string FileName { get; init; } = "";

	/// <summary>The size of the file, as it is shown, or null.</summary>
	[XmlAttribute("size")]
	public string Size { get; init; }

	/// <summary>The width the author gave the media, in CSS pixels. 0 lets the page decide.</summary>
	[XmlAttribute("width"), DefaultValue(0)]
	public int Width { get; init; }

	/// <summary>The height the author gave the media, in CSS pixels. 0 follows from its width.</summary>
	[XmlAttribute("height"), DefaultValue(0)]
	public int Height { get; init; }

	/// <summary>The height divided by the width, which keeps the media's place before it loads. 0 when unknown.</summary>
	[XmlAttribute("aspectRatio"), DefaultValue(0d)]
	public double AspectRatio { get; init; }

	/// <summary>Whether the media keeps its own scale rather than filling its frame.</summary>
	[XmlAttribute("preserveScale"), DefaultValue(false)]
	public bool PreserveScale { get; init; }

	/// <summary>Where the media stands when it is narrower than its container.</summary>
	[XmlAttribute("align"), DefaultValue(MediaAlignment.Default)]
	public MediaAlignment Align { get; init; }

	/// <summary>How wide the media is in relation to its page.</summary>
	[XmlAttribute("span"), DefaultValue(MediaSpan.Natural)]
	public MediaSpan Span { get; init; }

	/// <summary>The address that the source shows for the media, when it differs from <see cref="Url"/>.</summary>
	[XmlAttribute("displaySource")]
	public string DisplaySource { get; init; }

	/// <summary>The service whose player shows the media.</summary>
	[XmlAttribute("provider"), DefaultValue(EmbedProvider.None)]
	public EmbedProvider Provider { get; init; }

	/// <summary>The media's identifier at its service.</summary>
	[XmlAttribute("providerId")]
	public string ProviderId { get; init; }

	/// <summary>The caption.</summary>
	[XmlElement("Caption")]
	public RichText Caption { get; init; } = new();

	public bool ShouldSerializeCaption() => Caption is { IsEmpty: false };
}