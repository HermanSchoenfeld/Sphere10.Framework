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

/// <summary>A text box that holds an amount of money, shown as currency in the regional format.</summary>
[ToolboxItem(true)]
public class MoneyBox : NumericBoxBase<decimal> {

	private const string DEFAULT_FORMATSTRING = "C";

	public MoneyBox() {
		this.FormatString = DEFAULT_FORMATSTRING;
	}

	protected override bool CanParse(string text) => DoParse(text).HasValue;

	protected override decimal? DoParse(string text) => decimal.TryParse(text, NumberStyles.Any, NumberCulture, out var value) ? value : null;

	protected override string ToText(decimal value) => value.ToString(this.FormatString, NumberCulture);

	[DefaultValue(DEFAULT_FORMATSTRING)]
	[Category("Appearance")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public override string FormatString {
		get { return base.FormatString; }
		set { base.FormatString = value; }
	}


}

