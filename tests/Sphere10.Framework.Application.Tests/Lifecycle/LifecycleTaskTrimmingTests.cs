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
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// Trimming and Native AOT keep a registered task's constructors only when the registration's type parameter says the container
/// activates them. Without it a native application fails at startup with "A suitable constructor ... could not be located"
/// (7 December 2026, after AppLicensePro's initializers were renamed and no product root named them any more).
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class LifecycleTaskTrimmingTests {

	public static IEnumerable<MethodInfo> TaskRegistrations()
		=> typeof(ServiceCollectionExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static)
			.Concat(typeof(ApplicationPluginBuilderBase<,,>).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
			.Where(method => method.Name is "AddInitializer" or "AddFinalizer" && method.IsGenericMethodDefinition)
			.Where(method => method.GetParameters().All(parameter => !parameter.ParameterType.Name.StartsWith("Func")));

	/// <summary>Every type-based task registration keeps the task's public constructors.</summary>
	[TestCaseSource(nameof(TaskRegistrations))]
	public void RegistrationKeepsTheTaskConstructors(MethodInfo registration) {
		// Read the annotation of the task type parameter.
		var annotation = registration.GetGenericArguments().Single().GetCustomAttribute<DynamicallyAccessedMembersAttribute>();

		// It names the public constructors.
		Assert.That(annotation, Is.Not.Null, $"{registration.DeclaringType!.Name}.{registration}");
		Assert.That(annotation!.MemberTypes.HasFlag(DynamicallyAccessedMemberTypes.PublicConstructors), Is.True);
	}

	/// <summary>The source finds the four collection registrations and the two builder registrations.</summary>
	[Test]
	public void EveryTypeBasedRegistrationIsChecked()
		=> Assert.That(TaskRegistrations().Count(), Is.EqualTo(6));
}
