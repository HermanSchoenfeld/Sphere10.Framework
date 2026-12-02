// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests.Lifecycle;

/// <summary>The Application module registers the shared asynchronous scheduler as the default <see cref="IScheduler"/>, and keeps a host's own.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class SchedulerRegistrationTests {

	/// <summary>The default is the shared, started asynchronous scheduler, which the container does not dispose.</summary>
	[Test]
	public void TheApplicationModuleRegistersTheSharedAsynchronousScheduler() {
		// The module alone.
		var services = new ServiceCollection();
		new ModuleConfiguration().RegisterComponents(services);

		// The same instance as the static one, still running after the container is disposed.
		using (var provider = services.BuildServiceProvider())
			Assert.That(provider.GetRequiredService<IScheduler>(), Is.SameAs(Scheduler.Asynchronous));
		Assert.That(Scheduler.Asynchronous.Status, Is.Not.EqualTo(SchedulerStatus.Off));
	}

	/// <summary>A scheduler the host registered before the module is kept.</summary>
	[Test]
	public void TheApplicationModuleKeepsTheHostsScheduler() {
		// The host's own scheduler.
		using var scheduler = new Scheduler();
		var services = new ServiceCollection();
		services.AddSingleton<IScheduler>(scheduler);
		new ModuleConfiguration().RegisterComponents(services);

		// Only it is registered.
		using var provider = services.BuildServiceProvider();
		Assert.That(provider.GetServices<IScheduler>().Single(), Is.SameAs(scheduler));
	}
}
