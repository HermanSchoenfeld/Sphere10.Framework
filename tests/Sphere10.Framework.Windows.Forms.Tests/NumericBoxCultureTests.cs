// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;
using System.Threading;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>
/// The numeric boxes on a workstation whose regional format and display language differ, such as Australian formats with a British
/// display language. A box reads back the text it wrote, so the value it is given survives being shown, left and typed over.
/// </summary>
[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class NumericBoxCultureTests {

	[Test]
	public void AMoneyBoxShowsAndKeepsItsValueWhenTheDisplayLanguageHasAnotherCurrency() => WithCultures("en-AU", "en-GB", () => {
		using var box = new LeavableMoneyBox();
		var changes = 0;
		box.ValueChanged += (_, _) => changes++;
		box.Value = 4000.5m;
		Assert.That((box.Text, box.Value, changes), Is.EqualTo(("$4,000.50", (decimal?)4000.5m, 1)), "The box shows the amount in the regional format.");
		box.Leave();
		Assert.That((box.Text, box.Value), Is.EqualTo(("$4,000.50", (decimal?)4000.5m)), "Leaving the box keeps the amount.");

		// An amount typed without its symbol is formatted when the box is left
		box.Text = "125.5";
		Assert.That(box.Value, Is.EqualTo(125.5m));
		box.Leave();
		Assert.That((box.Text, box.Value), Is.EqualTo(("$125.50", (decimal?)125.5m)));

		// Text that is no amount is refused and the box goes back to what it held
		box.Text = "£12x";
		Assert.That((box.Text, box.Value), Is.EqualTo(("$125.50", (decimal?)125.5m)));
		box.Value = null;
		Assert.That((box.Text, box.Value), Is.EqualTo((string.Empty, (decimal?)null)));
	});

	[Test]
	public void ADecimalBoxReadsTheDecimalSeparatorItWrites() => WithCultures("de-DE", "en-US", () => {
		using var box = new LeavableDecimalBox();
		box.Value = 1.5m;
		Assert.That((box.Text, box.Value), Is.EqualTo(("1,5", (decimal?)1.5m)));
		box.Leave();
		Assert.That((box.Text, box.Value), Is.EqualTo(("1,5", (decimal?)1.5m)), "The display language reads the comma as a thousands separator, which made this 15.");
		box.Text = "2,25";
		Assert.That(box.Value, Is.EqualTo(2.25m));
	});

	[Test]
	public void AnIntBoxReadsTheNegativeSignItWrites() {
		// A regional format with a negative sign of its own, as several have
		var regional = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
		regional.NumberFormat.NegativeSign = "~";
		WithCultures(regional, CultureInfo.GetCultureInfo("en-US"), () => {
			using var box = new LeavableIntBox();
			box.Value = -5;
			Assert.That((box.Text, box.Value), Is.EqualTo(("~5", (int?)-5)));
			box.Leave();
			Assert.That((box.Text, box.Value), Is.EqualTo(("~5", (int?)-5)));
		});
	}

	[Test]
	public void ABoxParsesTheTextItIsAskedAboutAndNotTheTextItHolds() => WithCultures("en-US", "en-US", () => {
		using var box = new LeavableMoneyBox();
		box.Value = 10m;
		Assert.That(box.IsValid("abc"), Is.False, "The text asked about is no amount, although the box holds one.");
		Assert.That(box.IsValid("$12.00"), Is.True);
	});

	private static void WithCultures(string regional, string display, Action test)
		=> WithCultures(CultureInfo.GetCultureInfo(regional), CultureInfo.GetCultureInfo(display), test);

	// Runs a test under a regional format and a display language, and restores the thread's own afterwards
	private static void WithCultures(CultureInfo regional, CultureInfo display, Action test) {
		var thread = Thread.CurrentThread;
		var (previousRegional, previousDisplay) = (thread.CurrentCulture, thread.CurrentUICulture);
		thread.CurrentCulture = regional;
		thread.CurrentUICulture = display;
		try {
			test();
		} finally {
			thread.CurrentCulture = previousRegional;
			thread.CurrentUICulture = previousDisplay;
		}
	}

	private sealed class LeavableMoneyBox : MoneyBox {
		public void Leave() => OnLostFocus(EventArgs.Empty);
	}

	private sealed class LeavableDecimalBox : DecimalBox {
		public void Leave() => OnLostFocus(EventArgs.Empty);
	}

	private sealed class LeavableIntBox : IntBox {
		public void Leave() => OnLostFocus(EventArgs.Empty);
	}
}
