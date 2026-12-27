// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Globalization;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>A text box that holds a whole number, shown in the regional format.</summary>
[ToolboxItem(true)]
public class IntBox : NumericBoxBase<int> {

	protected override bool CanParse(string text) => DoParse(text).HasValue;

	protected override int? DoParse(string text) => int.TryParse(text, NumberStyles.Any, NumberCulture, out var value) ? value : null;

	protected override string ToText(int value) => value.ToString(this.FormatString, NumberCulture);

}

