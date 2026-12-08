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
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// The usage record, the count of starts and help are opt-in: the Application module registers none of them, and an application enables
/// each through its builder or service collection. Nothing here builds a usage record, so no test writes settings.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ProductUsageRegistrationTests {

	/// <summary>An application that enables nothing has no usage record, usage tokens, count of starts or help.</summary>
	[Test]
	public void TheApplicationModuleRegistersNoUsageRecordCountOrHelp() {
		// Register what the module supplies on its own.
		var services = new ServiceCollection();
		new ModuleConfiguration().RegisterComponents(services);

		// None of the opt-in services is among it.
		Assert.That(services.HasImplementationFor<IProductUsageServices>(), Is.False);
		Assert.That(services.HasImplementationFor<IHelpServices>(), Is.False);
		Assert.That(services.HasImplementation<ProductUsageInformationTokenResolver>(), Is.False);
		Assert.That(services.HasImplementation<IncrementUsageByOneInitializer>(), Is.False);
	}

	/// <summary>The usage record comes with its tokens and counts nothing, however often it is enabled.</summary>
	[Test]
	public void UsageServicesRegisterTheRecordAndItsTokensOnceWithoutCounting() {
		// Enable the record twice.
		var services = new ServiceCollection();
		services.AddProductUsageServices().AddProductUsageServices();

		// One record and one token resolver, and no start is counted.
		Assert.That(UsageRecords(services), Is.EqualTo(new[] { typeof(ProductUsageServices) }));
		Assert.That(TokenResolvers(services), Is.EqualTo(new[] { typeof(ProductUsageInformationTokenResolver) }));
		Assert.That(services.HasImplementation<IncrementUsageByOneInitializer>(), Is.False);
	}

	/// <summary>Tracking enables the record and counts each start once, whichever call enabled what before it.</summary>
	[Test]
	public void UsageTrackingCountsStartsOnce() {
		// Enable the record, then tracking twice.
		var services = new ServiceCollection();
		services.AddProductUsageServices().AddUsageTracking().AddUsageTracking();

		// One record, one token resolver and one process initializer that counts the start.
		Assert.That(UsageRecords(services), Is.EqualTo(new[] { typeof(ProductUsageServices) }));
		Assert.That(TokenResolvers(services), Is.EqualTo(new[] { typeof(ProductUsageInformationTokenResolver) }));
		var initializer = services.Single(descriptor => descriptor.ServiceType == typeof(IApplicationInitializer));
		Assert.That(initializer.ImplementationType, Is.EqualTo(typeof(IncrementUsageByOneInitializer)));
		Assert.That(initializer.IsKeyedService, Is.False, "The count belongs to the process, not to a plugin.");
	}

	/// <summary>A record or help that the host or a module registered first stays in place of the defaults.</summary>
	[Test]
	public void TheApplicationsOwnRecordAndHelpStay() {
		// The host registers its own record and help before enabling them.
		var services = new ServiceCollection();
		services.AddSingleton<IProductUsageServices, OwnUsageServices>();
		services.AddTransient<IHelpServices, OwnHelpServices>();
		services.AddUsageTracking().AddHelpServices();

		// Its own types are the only ones registered.
		Assert.That(UsageRecords(services), Is.EqualTo(new[] { typeof(OwnUsageServices) }));
		Assert.That(services.Where(descriptor => descriptor.ServiceType == typeof(IHelpServices)).Select(descriptor => descriptor.ImplementationType),
			Is.EqualTo(new[] { typeof(OwnHelpServices) }));
	}

	/// <summary>The builder calls register through the host's callbacks, before the modules, and website help needs no usage record.</summary>
	[Test]
	public void TheBuilderEnablesEachServiceBeforeTheModules() {
		// Compose a host that enables help and tracking, and register it without starting it.
		var builder = new Sphere10Framework()
			.Build()
			.WithProductInformation(product => product.ProductName = "Sample Product")
			.UseHelpServices()
			.UseUsageTracking()
			.AddModule<ModuleConfiguration>();
		var services = new ServiceCollection();
		builder.RegisterModules(services);

		// Each service is registered once beside the module's own.
		Assert.That(UsageRecords(services), Is.EqualTo(new[] { typeof(ProductUsageServices) }));
		Assert.That(services.Count(descriptor => descriptor.ImplementationType == typeof(IncrementUsageByOneInitializer)), Is.EqualTo(1));
		Assert.That(services.Count(descriptor => descriptor.ImplementationType == typeof(ProductUsageInformationTokenResolver)), Is.EqualTo(1));

		// Help is created from the website launcher and product information alone.
		using var provider = services.BuildServiceProvider();
		Assert.That(provider.GetRequiredService<IHelpServices>(), Is.TypeOf<StandardHelpServices>());
	}

	/// <summary>The usage tokens alone read the record, so other tokens are declined before the record is asked for.</summary>
	[Test]
	public void TheUsageResolverDeclinesOtherTokensWithoutReadingTheRecord() {
		// The resolver reads the record from the started Framework, which a fresh resolver has not asked for yet.
		var resolver = new ProductUsageInformationTokenResolver();

		// The product's other tokens are left to the other resolvers.
		Assert.That(resolver.TryResolve("ProductName", out var value), Is.False);
		Assert.That(value, Is.Null);
	}

	// The implementation types registered as the usage record.
	private static IEnumerable<Type> UsageRecords(IServiceCollection services)
		=> services.Where(descriptor => descriptor.ServiceType == typeof(IProductUsageServices)).Select(descriptor => descriptor.ImplementationType);

	// The implementation types registered as token resolvers.
	private static IEnumerable<Type> TokenResolvers(IServiceCollection services)
		=> services.Where(descriptor => descriptor.ServiceType == typeof(ITokenResolver)).Select(descriptor => descriptor.ImplementationType);

	#region Inner Types

	/// <summary>A usage record of the application's own, which no test reads.</summary>
	private sealed class OwnUsageServices : IProductUsageServices {

		/// <summary>An empty usage summary.</summary>
		public ProductUsageInformation ProductUsageInformation { get; } = new();

		/// <summary>No user properties.</summary>
		public IDictionary<string, object> UserEncryptedProperties { get; } = new Dictionary<string, object>();

		/// <summary>No machine properties.</summary>
		public IDictionary<string, object> SystemEncryptedProperties { get; } = new Dictionary<string, object>();

		/// <summary>Counts nothing.</summary>
		public void IncrementUsageByOne() {
		}
	}

	/// <summary>Help of the application's own, which no test shows.</summary>
	private sealed class OwnHelpServices : IHelpServices {

		/// <summary>Shows nothing.</summary>
		public Task ShowContextHelpAsync(IHelpableObject helpableObject, CancellationToken cancellationToken = default) => Task.CompletedTask;

		/// <summary>Shows nothing.</summary>
		public Task ShowHelpAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
	}

	#endregion
}
