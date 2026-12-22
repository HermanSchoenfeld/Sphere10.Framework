// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>A field of a telephone number, written as <see cref="Pattern"/> describes.</summary>
public sealed record PhoneBox : Field {

	/// <summary>The regular expression a telephone number matches as a whole: an optional plus, then digits, spaces, dots, dashes and brackets.</summary>
	public const string Pattern = @"\+?[0-9][0-9 ().\-]{4,23}";
}