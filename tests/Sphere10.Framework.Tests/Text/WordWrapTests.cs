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
public class WordWrapTests {

	[Test]
	public void WrapsAtWordBoundariesAndSplitsAnOverlongWord()
		=> Assert.That(Tools.Text.WordWrap("a string for wrapping 01234567890123", 10), Is.EqualTo(Lines("a string", "for", "wrapping", "0123456789", "0123")));

	[TestCase("abc defghi", 10, "abc defghi", TestName = "A line that fills the width exactly stays whole")]
	[TestCase("abc defghij", 10, "abc|defghij", TestName = "A line one character over the width wraps")]
	[TestCase("a  b", 10, "a  b", TestName = "Extra spaces within a line are kept")]
	[TestCase("", 10, "", TestName = "Empty text stays empty")]
	[TestCase("ab", 0, "a|b", TestName = "A width below one is treated as one")]
	public void WrapsToTheColumnWidth(string text, int columnWidth, string expectedLines)
		=> Assert.That(Tools.Text.WordWrap(text, columnWidth), Is.EqualTo(Lines(expectedLines.Split('|'))));

	[TestCase("one\r\ntwo\nthree", "one|two|three", TestName = "Line breaks of either style are kept")]
	[TestCase("one\n\ntwo", "one||two", TestName = "Blank lines are kept")]
	[TestCase("one\n", "one|", TestName = "A trailing line break is kept")]
	public void KeepsExistingLineBreaks(string text, string expectedLines)
		=> Assert.That(Tools.Text.WordWrap(text, 20), Is.EqualTo(Lines(expectedLines.Split('|'))));

	[Test]
	public void WrappedLinesRepeatTheIndentationOfTheirSourceLine()
		=> Assert.That(Tools.Text.WordWrap("top\n  indented words here", 10), Is.EqualTo(Lines("top", "  indented", "  words", "  here")));

	[Test]
	public void IndentationWiderThanTheWidthLeavesOneColumnForText()
		=> Assert.That(Tools.Text.WordWrap("    ab", 3), Is.EqualTo(Lines("  a", "  b")));

	[Test]
	public void IndentPrefixesEveryLineWithSpaces()
		=> Assert.That(Tools.Text.Indent("one\r\n\ntwo", 2), Is.EqualTo(Lines("  one", "  ", "  two")));

	[Test]
	public void IndentByZeroOnlyNormalizesLineBreaks()
		=> Assert.That(Tools.Text.Indent("one\ntwo", 0), Is.EqualTo(Lines("one", "two")));

	[Test]
	public void WrapAndIndentWrapsToTheWidthBeforeIndenting()
		=> Assert.That(Tools.Text.WrapAndIndent("a string for wrapping", 4, 10), Is.EqualTo(Lines("    a string", "    for", "    wrapping")));

	[Test]
	public void NullTextIsRejected() {
		Assert.That(() => Tools.Text.WordWrap(null, 10), Throws.ArgumentNullException);
		Assert.That(() => Tools.Text.Indent(null, 2), Throws.ArgumentNullException);
		Assert.That(() => Tools.Text.WrapAndIndent(null, 2, 10), Throws.ArgumentNullException);
	}

	[Test]
	public void NegativeIndentIsRejected()
		=> Assert.That(() => Tools.Text.Indent("one", -1), Throws.InstanceOf<ArgumentOutOfRangeException>());

	private static string Lines(params string[] lines) => string.Join(Environment.NewLine, lines);
}
