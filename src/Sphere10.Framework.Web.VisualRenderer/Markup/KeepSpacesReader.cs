// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using System.Xml;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Reads markup and reports whitespace inside its root as text. <see cref="System.Xml.Serialization.XmlSerializer"/> drops whitespace-only text
/// even where it is marked significant, which would lose the space between two inline elements (<c>&lt;Bold&gt;a&lt;/Bold&gt; &lt;Bold&gt;b&lt;/Bold&gt;</c>).
/// Whitespace outside the root stays whitespace, so the serializer still finds the root.
/// </summary>
internal sealed class KeepSpacesReader : XmlTextReader {

	public KeepSpacesReader(string text)
		: base(new StringReader(text)) {
		Text = text;
		WhitespaceHandling = WhitespaceHandling.All;
		DtdProcessing = DtdProcessing.Prohibit;
		XmlResolver = null;
		Normalization = true;
	}

	/// <summary>The markup being read, by whose places an element that reads itself finds its own text.</summary>
	public string Text { get; }

	public override XmlNodeType NodeType
		=> base.NodeType is XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace && Depth > 0 ? XmlNodeType.Text : base.NodeType;
}
