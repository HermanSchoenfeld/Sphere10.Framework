// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// Json.NET finds a reply type's constructors and properties only through reflection. Without an annotation on the response type
/// parameter, trimming removed them and a Native AOT client failed on every reply with "Unable to find a constructor to use for type
/// Sphere10.Framework.Result`1" (7 December 2026, licence activation in the native Lumina).
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class RestClientTrimmingTests {

	public static IEnumerable<MethodInfo> ResponseReaders()
		=> typeof(IRestClient).GetMethods()
			.Concat(typeof(RestClient).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
			.Concat(typeof(HttpResponseMessageExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static))
			.Where(method => method.IsGenericMethodDefinition);

	/// <summary>Every method that reads a typed reply keeps the reply type's constructors and properties.</summary>
	[TestCaseSource(nameof(ResponseReaders))]
	public void ReaderKeepsTheResponseMembers(MethodInfo reader) {
		// Read the annotation of the response type parameter.
		var annotation = reader.GetGenericArguments().Single().GetCustomAttribute<DynamicallyAccessedMembersAttribute>();

		// It names the public constructors and properties.
		Assert.That(annotation, Is.Not.Null, $"{reader.DeclaringType!.Name}.{reader}");
		Assert.That(annotation!.MemberTypes.HasFlag(DynamicallyAccessedMemberTypes.PublicConstructors), Is.True);
		Assert.That(annotation.MemberTypes.HasFlag(DynamicallyAccessedMemberTypes.PublicProperties), Is.True);
	}

	/// <summary>The source finds Get, Post, Patch and the typed Delete on the interface and the client, and the stream parser.</summary>
	[Test]
	public void EveryResponseReaderIsChecked()
		=> Assert.That(ResponseReaders().Count(), Is.EqualTo(9));
}
