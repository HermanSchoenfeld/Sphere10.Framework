// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class AsConcurrentTests {

	[Test]
	public void TheStreamLocksOnTheObjectItIsGiven() {
		var gate = new object();
		var stream = new MemoryStream().AsConcurrent(gate);
		Assert.That(stream.Lock, Is.SameAs(gate));
	}

	[Test]
	public void AStreamAlreadyUsingTheObjectIsReturnedAsItIs() {
		var gate = new object();
		var stream = new MemoryStream().AsConcurrent(gate);
		Assert.That(stream.AsConcurrent(gate), Is.SameAs(stream));
	}

	[Test]
	public void AStreamUsingAnotherObjectIsRefused() {
		var stream = new MemoryStream().AsConcurrent(new object());
		Assert.That(() => stream.AsConcurrent(new object()), Throws.ArgumentException);
	}
}
