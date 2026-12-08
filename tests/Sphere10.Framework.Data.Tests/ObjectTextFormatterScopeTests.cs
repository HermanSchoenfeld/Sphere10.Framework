// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using NUnit.Framework;

namespace Sphere10.Framework.Data.Tests;

/// <summary>
/// The static methods of <see cref="ObjectTextFormatter"/> write with the formatter a scope makes current. The current formatter is
/// process-wide, so these tests do not run beside others.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ObjectTextFormatterScopeTests {
	/// <summary>A scope makes its formatter current for the static methods, and its end restores the one it replaced.</summary>
	[Test]
	public void ScopesMakeAFormatterCurrentAndRestoreTheReplacedOne() {
		// Without a scope the reflection formatter is current.
		var value = new { Name = "alpha" };
		Assert.That(ObjectTextFormatter.Current, Is.SameAs(ObjectTextFormatter.Default));
		var shouting = new ShoutingFormatter();
		using (ObjectTextFormatter.EnterCurrentScope(shouting)) {
			// The static methods and token formatting write with the current formatter, and a nested scope replaces it for a while.
			Assert.That(ObjectTextFormatter.ToFlatSingleLine(value), Is.EqualTo("Name: ALPHA"));
			Assert.That(ObjectTextFormatter.FormatTokens("{Name}", value), Is.EqualTo("ALPHA"));
			using (ObjectTextFormatter.EnterCurrentScope(ObjectTextFormatter.Default))
				Assert.That(ObjectTextFormatter.ToFlatSingleLine(value), Is.EqualTo("Name: alpha"));
			Assert.That(ObjectTextFormatter.Current, Is.SameAs(shouting));
		}
		Assert.That(ObjectTextFormatter.Current, Is.SameAs(ObjectTextFormatter.Default));
	}

	#region Inner Types

	/// <summary>A formatter that writes every scalar in capitals.</summary>
	private sealed class ShoutingFormatter : ObjectTextFormatter {
		/// <summary>The default text in capitals.</summary>
		protected override string FormatScalar(object value) => base.FormatScalar(value).ToUpperInvariant();
	}

	#endregion
}
