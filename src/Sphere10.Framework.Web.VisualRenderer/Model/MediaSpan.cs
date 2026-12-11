// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>How wide a media block is in relation to its page.</summary>
public enum MediaSpan {

	/// <summary>Its own width, when it has one, and otherwise as the theme decides.</summary>
	Natural,

	/// <summary>The width of the page's text.</summary>
	PageWidth,

	/// <summary>The whole width of the window.</summary>
	FullWidth
}
