// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Protocols.Tests;

/// <summary>Guards the rule that a method which returns a task is named with the <c>Async</c> suffix, for every type of the protocols library.</summary>
[TestFixture]
[Category("Architecture")]
public class KademliaNamingTests {
	private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
	private static readonly Regex _localFunction = new(@"g__(\w+)\|", RegexOptions.CultureInvariant);

	/// <summary>Every method of the library that returns a task carries the suffix, whatever its visibility, and so does every local function.</summary>
	[Test]
	public void TaskReturningMethodsCarryTheAsyncSuffix() {
		// The types the compiler generates for closures are among the library's types, so their local functions are found as well
		var unsuffixed = typeof(KademliaNode).Assembly.GetTypes().SelectMany(type => type.GetMethods(Declared))
			.Where(method => IsTask(method.ReturnType) && !method.IsSpecialName).Select(WrittenName)
			.Where(name => name is not null && !name.EndsWith("Async", StringComparison.Ordinal))
			.Distinct().OrderBy(name => name, StringComparer.Ordinal).ToArray();
		Assert.That(unsuffixed, Is.Empty, "Name a method that returns a task with the Async suffix.");
	}

	// The name a method has in source, which for a local function is inside the name the compiler gave it. A lambda has none.
	private static string WrittenName(MethodInfo method) {
		var local = _localFunction.Match(method.Name);
		return local.Success ? local.Groups[1].Value : method.Name.Contains('<') ? null : method.Name;
	}

	private static bool IsTask(Type type) {
		var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
		return definition == typeof(Task) || definition == typeof(Task<>) || definition == typeof(ValueTask) || definition == typeof(ValueTask<>);
	}
}
