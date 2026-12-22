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
/// <summary>How wide the author made a page.</summary>
public enum PageWidth {
	/// <summary>As the theme decides.</summary>
	Default,
	/// <summary>The narrow column of a document.</summary>
	Normal,
	/// <summary>As wide as the window.</summary>
	Full
}