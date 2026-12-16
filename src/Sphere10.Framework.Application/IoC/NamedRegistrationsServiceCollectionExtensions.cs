// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sphere10.Framework;
using Sphere10.Framework.Application;

namespace Microsoft.Extensions.DependencyInjection;

public static class IServiceCollectionNamedRegistrationsExtensions {

	/// <summary>Whether a name is taken for a service type, by a type or instance of any collection or by a factory of this one.</summary>
	/// <typeparam name="TService">The service type.</typeparam>
	/// <param name="services">The collection whose factory registrations are searched.</param>
	/// <param name="name">The name asked about.</param>
	public static bool HasNamedImplementationFor<TService>(this IServiceCollection services, string name) {
		// A type or an instance is recorded in the process-wide map.
		if (NamedLookupInfo.TryGetMap(typeof(TService), out var serviceMap) && serviceMap.ContainsKey(name))
			return true;

		// A factory is a keyed registration of this collection.
		return services.Any(item => item.IsKeyedService && item.ServiceType == typeof(TService) && name.Equals(item.ServiceKey));
	}

	public static void AddNamedTransient<TService, TImpl>(this IServiceCollection services, string name)
		=> services.AddNamed(ServiceDescriptor.Transient(typeof(TService), typeof(TImpl)), name);


	public static void AddNamedSingleton<TService, TImpl>(this IServiceCollection services, string name)
		=> services.AddNamed(ServiceDescriptor.Singleton(typeof(TService), typeof(TImpl)), name);

	public static void AddNamedSingleton<TService>(this IServiceCollection services, TService instance, string name)
		where TService : class
		=> services.AddNamed(ServiceDescriptor.Singleton(instance), name);

	/// <summary>Registers a factory under a name, whose one result serves every resolution of that name.</summary>
	/// <typeparam name="TService">The service type.</typeparam>
	/// <param name="services">The collection to register in. The name belongs to this collection only.</param>
	/// <param name="name">The name the implementation is resolved by.</param>
	/// <param name="factory">Creates the implementation the first time the name is resolved.</param>
	public static void AddNamedSingleton<TService>(this IServiceCollection services, string name, Func<IServiceProvider, TService> factory)
		where TService : class
		=> services.AddNamed(ServiceDescriptor.Singleton(typeof(TService), factory), name);

	/// <summary>Registers a factory under a name, which creates a new implementation for every resolution of that name.</summary>
	/// <typeparam name="TService">The service type.</typeparam>
	/// <param name="services">The collection to register in. The name belongs to this collection only.</param>
	/// <param name="name">The name the implementation is resolved by.</param>
	/// <param name="factory">Creates the implementation each time the name is resolved.</param>
	public static void AddNamedTransient<TService>(this IServiceCollection services, string name, Func<IServiceProvider, TService> factory)
		where TService : class
		=> services.AddNamed(ServiceDescriptor.Transient(typeof(TService), factory), name);

	/// <summary>Registers a service descriptor under a name.</summary>
	/// <param name="services">The collection to register in.</param>
	/// <param name="item">The descriptor, with an implementation type, an instance or a factory.</param>
	/// <param name="name">The name the implementation is resolved by.</param>
	/// <remarks>
	/// A type or an instance is recorded in the process-wide map by its concrete type. A factory has no concrete type, so it becomes a
	/// keyed registration of this collection, which <see cref="NamedLookup{T}"/> reads beside the map. Several factories may
	/// therefore return the same concrete type under different names, and another collection may reuse the names.
	/// </remarks>
	public static void AddNamed(this IServiceCollection services, ServiceDescriptor item, string name) {
		// The name takes the place of a key, so a descriptor that already has one cannot be named.
		Guard.Against(item.IsKeyedService, "Cannot register a keyed service under a name");

		// A factory is registered by its name as the key, with the lookup that resolves it.
		if (item.ImplementationFactory != null) {
			var taken = NamedLookupInfo.TryGetMap(item.ServiceType, out var typeMap) && typeMap.ContainsKey(name) ||
				services.Any(other => other.IsKeyedService && other.ServiceType == item.ServiceType && name.Equals(other.ServiceKey));
			Guard.Against(taken, $"A {item.ServiceType.Name} named '{name}' is already registered");
			var lookupType = typeof(INamedLookup<>).MakeGenericType(item.ServiceType);
			services.TryAdd(ServiceDescriptor.Singleton(lookupType, typeof(NamedLookup<>).MakeGenericType(item.ServiceType)));
			services.Add(new ServiceDescriptor(item.ServiceType, name, (provider, _) => item.ImplementationFactory(provider), item.Lifetime));
			return;
		}

		// A type or an instance is recorded by its concrete type in the process-wide map.
		Guard.Against(item.ImplementationType == null && item.ImplementationInstance == null, "Cannot register a named service without an implementation");
		Guard.Ensure(item.ServiceType != item.ImplementationType, "Cannot register named concrete types"); // can't have named concrete types

		var implementationType = item.ImplementationType ?? item.ImplementationInstance.GetType();

		// Find the NamedLookup info for type
		if (!NamedLookupInfo.TryGetMap(item.ServiceType, out var serviceMap)) {
			// First named lookup for this type, so setup the info and register the INamedLookup'
			serviceMap = new Dictionary<string, Type>();
			NamedLookupInfo.RegisterMap(item.ServiceType, serviceMap);

			// Register INamedLookup<TService> -> NamedLookup<TService>
			var namedLookupInterfaceType = typeof(INamedLookup<>).MakeGenericType(item.ServiceType);
			var namedLookupConcreteType = typeof(NamedLookup<>).MakeGenericType(item.ServiceType);
			services.Add(ServiceDescriptor.Singleton(namedLookupInterfaceType, namedLookupConcreteType));
		}

		// Register the concrete type (this is used to construct the explicit 
		if (item.ImplementationInstance != null)
			services.Add(ServiceDescriptor.Singleton(implementationType, item.ImplementationInstance));
		else
			services.Add(ServiceDescriptor.Describe(item.ImplementationType, implementationType, item.Lifetime));

		// Add the service type as a singleton factory to the concrete type
		services.Add(ServiceDescriptor.Singleton(item.ServiceType, provider => provider.GetService(implementationType)));

		// Remember the type & name to implementation type in service map
		serviceMap.Add(name, implementationType);
	}


}

