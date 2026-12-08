// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Sphere10.Framework.Application;

/// <summary>
/// Enables the product's usage record for an application. Without one of these calls the Framework keeps no usage record, so nothing
/// reads or writes the encrypted usage settings, no start is counted and the usage tokens stay as written.
/// </summary>
public static class ProductUsageExtensions {

	/// <summary>Registers the usage record and the usage tokens, without counting the application's starts.</summary>
	public static Sphere10FrameworkBuilder UseProductUsageServices(this Sphere10FrameworkBuilder builder) {
		Guard.ArgumentNotNull(builder, nameof(builder));
		return builder.AddServices(services => services.AddProductUsageServices());
	}

	/// <summary>Registers the usage record and the usage tokens, and counts every start of the application in the record.</summary>
	public static Sphere10FrameworkBuilder UseUsageTracking(this Sphere10FrameworkBuilder builder) {
		Guard.ArgumentNotNull(builder, nameof(builder));
		return builder.AddServices(services => services.AddUsageTracking());
	}

	/// <summary>
	/// Registers <see cref="ProductUsageServices"/> as the <see cref="IProductUsageServices"/> singleton unless one is registered already, and
	/// the <see cref="ProductUsageInformationTokenResolver"/> once. The record encrypts its properties with the entry assembly's
	/// <see cref="AssemblyApplicationSecretAttribute"/>, so an application that enables it declares one.
	/// </summary>
	public static IServiceCollection AddProductUsageServices(this IServiceCollection services) {
		Guard.ArgumentNotNull(services, nameof(services));

		// A record that the host or a module registered first stays in place, and repeated calls add nothing.
		services.TryAddSingleton<IProductUsageServices, ProductUsageServices>();
		services.TryAddEnumerable(ServiceDescriptor.Transient<ITokenResolver, ProductUsageInformationTokenResolver>());
		return services;
	}

	/// <summary>
	/// Registers the usage record as <see cref="AddProductUsageServices"/> does and the process initializer
	/// <see cref="IncrementUsageByOneInitializer"/> once, which counts the start for the user and for the machine.
	/// </summary>
	public static IServiceCollection AddUsageTracking(this IServiceCollection services) {
		Guard.ArgumentNotNull(services, nameof(services));

		// The start is counted on the record that the application uses, once however often tracking is enabled.
		services.AddProductUsageServices();
		services.TryAddEnumerable(ServiceDescriptor.Transient<IApplicationInitializer, IncrementUsageByOneInitializer>());
		return services;
	}
}
