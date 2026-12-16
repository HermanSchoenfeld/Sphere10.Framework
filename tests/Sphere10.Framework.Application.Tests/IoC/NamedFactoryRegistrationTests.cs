// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// A service is registered under a name with a factory. Such a registration belongs to its service collection alone, so two hosts
/// in one process, or two tests, use the same name without meeting.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class NamedFactoryRegistrationTests {

	/// <summary>A singleton factory runs once for a provider, when the name is first asked for.</summary>
	[Test]
	public void ASingletonFactoryRunsOnceForAProvider() {
		// Register a factory that counts its runs.
		var runs = 0;
		var services = new ServiceCollection();
		services.AddNamedSingleton<IGreeter>("hello", _ => new Greeter("Hello " + ++runs));
		using var provider = services.BuildServiceProvider();

		// Nothing runs until the name is asked for, and then the one instance is kept.
		Assert.That(runs, Is.Zero);
		Assert.That(provider.GetNamedService<IGreeter>("hello"), Is.SameAs(provider.GetNamedService<IGreeter>("hello")));
		Assert.That(provider.GetNamedService<IGreeter>("hello").Text, Is.EqualTo("Hello 1"));
	}

	/// <summary>A transient factory runs for each request.</summary>
	[Test]
	public void ATransientFactoryRunsForEachRequest() {
		// Register a factory that counts its runs.
		var runs = 0;
		var services = new ServiceCollection();
		services.AddNamedTransient<IGreeter>("hello", _ => new Greeter("Hello " + ++runs));
		using var provider = services.BuildServiceProvider();

		// Each request gets an instance of its own.
		Assert.That(provider.GetNamedService<IGreeter>("hello").Text, Is.EqualTo("Hello 1"));
		Assert.That(provider.GetNamedService<IGreeter>("hello").Text, Is.EqualTo("Hello 2"));
	}

	/// <summary>The factory is given the provider it runs for, so that it can use the host's other services.</summary>
	[Test]
	public void AFactoryIsGivenItsProvider() {
		// A named service built from an ordinary one.
		var services = new ServiceCollection();
		services.AddSingleton(new Greeter("Good day"));
		services.AddNamedSingleton<IGreeter>("loud", provider => new Greeter(provider.GetRequiredService<Greeter>().Text.ToUpperInvariant()));
		using var built = services.BuildServiceProvider();

		// The factory read the ordinary service.
		Assert.That(built.GetNamedService<IGreeter>("loud").Text, Is.EqualTo("GOOD DAY"));
	}

	/// <summary>Several names of one service type live side by side, and a name nobody registered resolves to nothing.</summary>
	[Test]
	public void EachNameHasItsOwnFactory() {
		// Two names of one service type.
		var services = new ServiceCollection();
		services.AddNamedSingleton<IGreeter>("hello", _ => new Greeter("Hello"));
		services.AddNamedSingleton<IGreeter>("bye", _ => new Greeter("Goodbye"));
		using var provider = services.BuildServiceProvider();

		// Each resolves to its own, and the collection and the provider both know which names exist.
		Assert.That(provider.GetNamedService<IGreeter>("hello").Text, Is.EqualTo("Hello"));
		Assert.That(provider.GetNamedService<IGreeter>("bye").Text, Is.EqualTo("Goodbye"));
		Assert.That(provider.GetNamedService<IGreeter>("unknown"), Is.Null);
		Assert.That(services.HasNamedImplementationFor<IGreeter>("hello"), Is.True);
		Assert.That(services.HasNamedImplementationFor<IGreeter>("unknown"), Is.False);
	}

	/// <summary>Two collections use one name for different factories, which the process-wide name map of type registrations cannot do.</summary>
	[Test]
	public void TwoCollectionsKeepTheirOwnFactoriesUnderOneName() {
		// Two hosts that each register the same name.
		var first = new ServiceCollection();
		var second = new ServiceCollection();
		first.AddNamedSingleton<IGreeter>("hello", _ => new Greeter("First"));
		second.AddNamedSingleton<IGreeter>("hello", _ => new Greeter("Second"));
		using var firstProvider = first.BuildServiceProvider();
		using var secondProvider = second.BuildServiceProvider();

		// Each host gets its own.
		Assert.That(firstProvider.GetNamedService<IGreeter>("hello").Text, Is.EqualTo("First"));
		Assert.That(secondProvider.GetNamedService<IGreeter>("hello").Text, Is.EqualTo("Second"));
	}

	/// <summary>A collection refuses a name that it already holds.</summary>
	[Test]
	public void ANameIsRegisteredOnceInACollection() {
		// A name that is taken.
		var services = new ServiceCollection();
		services.AddNamedSingleton<IGreeter>("hello", _ => new Greeter("Hello"));

		// A second factory under it is refused.
		Assert.That(() => services.AddNamedSingleton<IGreeter>("hello", _ => new Greeter("Again")), Throws.InstanceOf<InvalidOperationException>());
	}

	#region Inner Types

	/// <summary>The service the tests register under names.</summary>
	private interface IGreeter {

		/// <summary>What the greeter says.</summary>
		string Text { get; }
	}

	/// <summary>A greeter that says a fixed text.</summary>
	private sealed class Greeter : IGreeter {

		/// <summary>Creates the greeter.</summary>
		/// <param name="text">What it says.</param>
		public Greeter(string text) => Text = text;

		/// <summary>What the greeter says.</summary>
		public string Text { get; }
	}

	#endregion
}
