// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>
/// Guards the rule that a method which returns a task is named with the <c>Async</c> suffix, for the protocol channels, the UDP server and the
/// orchestrator.
/// </summary>
[TestFixture]
[Category("Architecture")]
public class AsynchronousNamingTests {
	private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
	private static readonly Regex _localFunction = new(@"g__(\w+)\|", RegexOptions.CultureInvariant);

	/// <summary>Every method of a channel, the UDP server or the orchestrator that returns a task carries the suffix, whatever its visibility.</summary>
	[Test]
	public void TaskReturningMethodsOfTheTransportsCarryTheAsyncSuffix() {
		// The channels are every type of the library that derives from the channel base. A local function that captures a variable is compiled into
		// a type nested in its owner, so the nested types count as their owner.
		var unsuffixed = typeof(ProtocolChannel).Assembly.GetTypes().Where(type => Owners(type).Any(IsTransport))
			.SelectMany(type => type.GetMethods(Declared)).Where(method => IsTask(method.ReturnType) && !method.IsSpecialName)
			.Select(method => (Owner: Owners(method.DeclaringType).First(IsTransport).Name, Name: WrittenName(method)))
			.Where(method => method.Name is not null && !method.Name.EndsWith("Async", StringComparison.Ordinal))
			.Select(method => $"{method.Owner}.{method.Name}").Distinct().OrderBy(name => name, StringComparer.Ordinal).ToArray();
		Assert.That(unsuffixed, Is.Empty, "Name a method that returns a task with the Async suffix.");
	}

	private static bool IsTransport(Type type)
		=> typeof(ProtocolChannel).IsAssignableFrom(type) || type == typeof(UDPServer) || type == typeof(ProtocolOrchestrator);

	// The type and the types that it is nested in, innermost first.
	private static IEnumerable<Type> Owners(Type type) {
		for (var owner = type; owner is not null; owner = owner.DeclaringType)
			yield return owner;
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
