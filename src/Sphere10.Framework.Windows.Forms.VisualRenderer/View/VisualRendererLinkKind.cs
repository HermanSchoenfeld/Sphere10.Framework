// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>Where an address leads that a shown document asks the browser to go to, which decides whether the view follows it.</summary>
public enum VisualRendererLinkKind {

	/// <summary>The shown document itself, such as one of its own anchors. The view goes there.</summary>
	Document,

	/// <summary>A page on the web, at an <c>http</c> or <c>https</c> address. The view never shows it, and may hand it to the default browser.</summary>
	External,

	/// <summary>Anything else, such as a file, a script, another address of the document's own origin or an application's own scheme. The view refuses it.</summary>
	Refused
}
