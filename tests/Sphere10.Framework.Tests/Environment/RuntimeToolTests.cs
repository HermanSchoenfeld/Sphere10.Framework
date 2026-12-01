// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class RuntimeToolTests {

	[Test]
	public void ConsoleWidthIsTheFallbackWhenOutputIsRedirected() {
		Assume.That(Console.IsOutputRedirected, Is.True, "The test host redirects standard output");
		Assert.That(Tools.Runtime.GetConsoleWidth(123), Is.EqualTo(123));
	}

	[Test]
	public void ConsoleWidthIsAtLeastOneColumn()
		=> Assert.That(Tools.Runtime.GetConsoleWidth(), Is.GreaterThanOrEqualTo(1));

	[TestCase(0)]
	[TestCase(-1)]
	public void ConsoleWidthFallbackBelowOneColumnIsRejected(int fallback)
		=> Assert.That(() => Tools.Runtime.GetConsoleWidth(fallback), Throws.InstanceOf<ArgumentOutOfRangeException>());
}
