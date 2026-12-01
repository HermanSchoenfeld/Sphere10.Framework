// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using NUnit.Framework;
namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class StringTests {


	[Test]
	public void TrimStart_1() {
		Assert.That("alpha".TrimStart("alpha"), Is.EqualTo(""));
	}

	[Test]
	public void TrimStart_2() {
		Assert.That("alpha1".TrimStart("alpha"), Is.EqualTo("1"));
	}

	[Test]
	public void TrimStart_3() {
		Assert.That("1alpha2".TrimStart("alpha"), Is.EqualTo("1alpha2"));
	}


	[Test]
	public void TrimStart_4() {
		Assert.That("aLphA".TrimStart("alpha", false), Is.EqualTo(""));
	}

	[Test]
	public void TrimStart_5() {
		Assert.That("AlpHa1".TrimStart("alpha", false), Is.EqualTo("1"));
	}

	[Test]
	public void TrimStart_6() {
		Assert.That("1aLPha2".TrimStart("alpha", false), Is.EqualTo("1aLPha2"));
	}


	[Test]
	public void TrimEnd_1() {
		Assert.That("alpha".TrimEnd("alpha"), Is.EqualTo(""));
	}

	[Test]
	public void TrimEnd_2() {
		Assert.That("1alpha".TrimEnd("alpha"), Is.EqualTo("1"));
	}

	[Test]
	public void TrimEnd_3() {
		Assert.That("1aLpha2".TrimEnd("alpha"), Is.EqualTo("1aLpha2"));
	}

	[Test]
	public void TrimEnd_4() {
		Assert.That("alpHa".TrimEnd("alpha", false), Is.EqualTo(""));
	}

	[Test]
	public void TrimEnd_5() {
		Assert.That("1AlphA".TrimEnd("alpha", false), Is.EqualTo("1"));
	}

	[Test]
	public void TrimEnd_6() {
		Assert.That("1alpHa2".TrimEnd("alpha", false), Is.EqualTo("1alpHa2"));
	}

	[TestCase("alpha", 5, "alpha")]
	[TestCase("alpha", 99, "alpha")]
	[TestCase("alpha", 3, "alp")]
	[TestCase("alpha", 0, "")]
	[TestCase("", 0, "")]
	// Each of these letters takes two bytes in UTF-8, so an odd budget leaves a byte unused
	[TestCase("äöü", 6, "äöü")]
	[TestCase("äöü", 5, "äö")]
	[TestCase("äöü", 1, "")]
	// A character outside the basic plane is a surrogate pair in the string and four bytes in UTF-8: it is kept whole or left out
	[TestCase("a\U0001F600b", 5, "a\U0001F600")]
	[TestCase("a\U0001F600b", 4, "a")]
	[TestCase("a\U0001F600b", 6, "a\U0001F600b")]
	public void TruncateToByteCount_KeepsTheLongestWholeCharacterPrefixThatFits(string value, int maxByteCount, string expected) {
		var truncated = value.TruncateToByteCount(System.Text.Encoding.UTF8, maxByteCount);
		Assert.That(truncated, Is.EqualTo(expected));
		Assert.That(System.Text.Encoding.UTF8.GetByteCount(truncated), Is.LessThanOrEqualTo(maxByteCount));
	}

	[Test]
	public void TruncateToByteCount_CountsBytesInTheGivenEncoding() {
		// Two bytes for each UTF-16 code unit: the pair is four bytes there too, and each plain letter two
		Assert.That("a\U0001F600b".TruncateToByteCount(System.Text.Encoding.Unicode, 5), Is.EqualTo("a"));
		Assert.That("a\U0001F600b".TruncateToByteCount(System.Text.Encoding.Unicode, 6), Is.EqualTo("a\U0001F600"));
		Assert.That("alpha".TruncateToByteCount(System.Text.Encoding.ASCII, 2), Is.EqualTo("al"));
	}

	[Test]
	public void TruncateToByteCount_LeavesNullAsItIsAndRejectsANegativeBudgetOrNoEncoding() {
		Assert.That(((string)null).TruncateToByteCount(System.Text.Encoding.UTF8, 4), Is.Null);
		Assert.That(() => "alpha".TruncateToByteCount(System.Text.Encoding.UTF8, -1), Throws.InstanceOf<System.ArgumentException>());
		Assert.That(() => "alpha".TruncateToByteCount(null, 4), Throws.InstanceOf<System.ArgumentException>());
	}
}

