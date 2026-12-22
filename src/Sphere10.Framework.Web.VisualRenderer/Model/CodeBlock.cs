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
/// <summary>A block of code. Code inside a line is <see cref="Code"/>.</summary>
public sealed record CodeBlock : Block {

	/// <summary>The code.</summary>
	[XmlText]
	public string Code { get; init; } = "";

	/// <summary>The language the code is written in.</summary>
	[XmlAttribute("language"), DefaultValue(CodeLanguage.Text)]
	public CodeLanguage Language { get; init; } = CodeLanguage.Text;

	/// <summary>Whether long lines wrap rather than scroll.</summary>
	[XmlAttribute("wrap"), DefaultValue(false)]
	public bool Wrap { get; init; }

	/// <summary>The caption.</summary>
	[XmlElement("Caption")]
	public RichText Caption { get; init; } = new();

	public bool ShouldSerializeCaption() => Caption is { IsEmpty: false };
}