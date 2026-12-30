// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Drawing;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Sphere10.Framework.Windows.Forms;
using Sphere10.Framework.Windows.Forms.VisualCalendar;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>Texts the controls show, checked without creating a window.</summary>
[TestFixture]
public class PresentationTextTests {

	[Test]
	public void AColorWithoutANameIsCaptionedInWebNotation() {
		Assert.That(ColorPicker.GetColorCaption(Color.Red), Is.EqualTo("Red"));
		Assert.That(ColorPicker.GetColorCaption(Color.FromArgb(255, 255, 0, 0)), Is.EqualTo("#FF0000"));
		Assert.That(ColorPicker.GetColorCaption(Color.FromArgb(18, 52, 86)), Is.EqualTo("#123456"));
		Assert.That(ColorPicker.GetColorCaption(Color.FromArgb(128, 255, 0, 0)), Is.EqualTo("#80FF0000"));
		Assert.That(ColorPicker.GetColorCaption(SystemColors.Window), Is.EqualTo("Window"));
	}

	[Test]
	public void TheCalendarRowSizesAreSpelledCorrectly() {
		var captions = Enum.GetValues<TimePeriodType>()
			.Select(value => typeof(TimePeriodType).GetField(value.ToString()).GetCustomAttribute<System.ComponentModel.DescriptionAttribute>().Description);
		Assert.That(captions, Is.EqualTo(new[] { "By Hour", "By Half Hour", "By Quarter Hour", "By Month" }));
	}

	[Test]
	public void AGridColumnIsNotRightAlignedUnlessItSaysSo() {
		IVisualGridColumn column = new VisualGridColumn<object> { DisplayType = VisualGridCellDisplayType.Currency };
		Assert.That(column.Traits, Is.EqualTo(VisualGridColumnTraits.None));
		column = new VisualGridColumn<object> { Traits = VisualGridColumnTraits.RightAligned };
		Assert.That(column.Traits.HasFlag(VisualGridColumnTraits.RightAligned), Is.True);
	}
}
