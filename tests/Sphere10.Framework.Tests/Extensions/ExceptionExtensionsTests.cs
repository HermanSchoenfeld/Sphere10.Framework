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

/// <summary>The text an exception gives a user: its own message, never the name of a parameter the user cannot see.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ExceptionExtensionsTests {

	/// <summary>An argument exception's message loses the parameter name the runtime appends.</summary>
	[Test]
	public void AnArgumentExceptionGivesItsMessageWithoutTheParameter() {
		// The message the code wrote, and nothing about the parameter.
		var error = new ArgumentException("Publisher website must be an absolute HTTP or HTTPS URL without credentials.", "WebsiteUrl");
		Assert.That(error.Message, Does.Contain("WebsiteUrl"));
		Assert.That(error.ToUserMessage(), Is.EqualTo("Publisher website must be an absolute HTTP or HTTPS URL without credentials."));
	}

	/// <summary>The other argument exceptions keep the rest of their message, such as the actual value of an out-of-range one.</summary>
	[Test]
	public void OtherArgumentExceptionsKeepTheRestOfTheirMessage() {
		// A null argument keeps the runtime's sentence.
		Assert.That(new ArgumentNullException("productCode").ToUserMessage(), Is.EqualTo(new ArgumentNullException().Message));

		// An out-of-range argument keeps its actual value.
		var outOfRange = new ArgumentOutOfRangeException("seats", 0, "Max Seats: At Least 1");
		Assert.That(outOfRange.ToUserMessage(), Does.StartWith("Max Seats: At Least 1").And.Contain("0").And.Not.Contain("seats"));

		// An argument exception without a parameter, and any other exception, give their message as it is.
		Assert.That(new ArgumentException("Name: Required").ToUserMessage(), Is.EqualTo("Name: Required"));
		Assert.That(new InvalidOperationException("Product: Locked").ToUserMessage(), Is.EqualTo("Product: Locked"));
	}

	/// <summary>An aggregate of one exception gives that exception's message, and an aggregate of several its own.</summary>
	[Test]
	public void ASingleWrappedExceptionSpeaksForItself() {
		// One wrapped exception.
		var single = new AggregateException(new ArgumentException("Version: Invalid", "version"));
		Assert.That(single.ToUserMessage(), Is.EqualTo("Version: Invalid"));

		// Several.
		var several = new AggregateException(new InvalidOperationException("First"), new InvalidOperationException("Second"));
		Assert.That(several.ToUserMessage(), Is.EqualTo(several.Message));
	}

	/// <summary>The display paragraph of nested exceptions leaves the parameter names out as well.</summary>
	[Test]
	public void TheDisplayStringLeavesTheParameterOut() {
		// An argument exception inside another.
		var error = new InvalidOperationException("Save failed", new ArgumentException("Email: Invalid", "email"));
		Assert.That(error.ToDisplayString(), Is.EqualTo("Save failed. Email: Invalid."));
	}
}
