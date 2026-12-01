// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Drawing;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Tests;

/// <summary>Covers the read of a UI Automation bounding rectangle, which takes whatever a provider reports.</summary>
[TestFixture, Parallelizable(ParallelScope.Children)]
public class WindowsUiAutomationBoundsTests {

	/// <summary>Left, top, width and height become a rectangle in the same units.</summary>
	[Test]
	public void FourFiniteNumbersWithASizeAreARectangle() {
		// A provider reports doubles.
		Assert.That(WindowsUiAutomationComObject.TryReadBounds(new[] { 10.5, -20d, 300d, 40.25 }, out var bounds), Is.True);
		Assert.That(bounds, Is.EqualTo(new RectangleF(10.5f, -20f, 300f, 40.25f)));
	}

	/// <summary>Anything else is refused and leaves an empty rectangle.</summary>
	[TestCase(null)]
	[TestCase("10,20,30,40")]
	[TestCase(new[] { 1d, 2d, 3d })]
	[TestCase(new[] { 1d, 2d, 3d, 4d, 5d })]
	[TestCase(new[] { 1d, 2d, 0d, 4d })]
	[TestCase(new[] { 1d, 2d, 3d, -4d })]
	[TestCase(new[] { double.NaN, 2d, 3d, 4d })]
	[TestCase(new[] { 1d, double.PositiveInfinity, 3d, 4d })]
	[TestCase(new[] { 1d, 2d, 1e300, 4d })]
	public void AnythingElseIsRefused(object value) {
		// Nothing of a refused value reaches the caller.
		Assert.That(WindowsUiAutomationComObject.TryReadBounds(value, out var bounds), Is.False);
		Assert.That(bounds, Is.EqualTo(RectangleF.Empty));
	}

	/// <summary>Finite numbers whose right or bottom edge is not finite are refused as well.</summary>
	[Test]
	public void AnEdgeBeyondTheNumberRangeIsRefused()
		=> Assert.That(WindowsUiAutomationComObject.TryReadBounds(new[] { 3e38, 2d, 3e38, 4d }, out _), Is.False);
}
