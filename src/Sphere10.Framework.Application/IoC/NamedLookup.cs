// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;

namespace Sphere10.Framework.Application;

/// <summary>
/// Resolves the named implementations of one service type. A type or an instance registered under a name is found through the
/// process-wide name map, and a factory registered under a name is found as a keyed service of the provider.
/// </summary>
/// <typeparam name="T">The service type.</typeparam>
public class NamedLookup<T> : INamedLookup<T> {
	private readonly IReadOnlyDictionary<string, Type> _serviceMap;

	private readonly IServiceProvider _serviceProvider;

	/// <summary>Creates the lookup over a provider.</summary>
	/// <param name="serviceProvider">The provider that creates the implementations.</param>
	public NamedLookup(IServiceProvider serviceProvider) {
		// A service type that was only ever named through factories has no map, which is the same as an empty one.
		_serviceProvider = serviceProvider;
		_serviceMap = NamedLookupInfo.TryGetMap(typeof(T), out var serviceMap) ? serviceMap : new Dictionary<string, Type>();
	}

	/// <summary>The implementation registered under a name, or the default when the name is not registered.</summary>
	/// <param name="name">The name.</param>
	public T this[string name]
		=> _serviceMap.TryGetValue(name, out var serviceType)
			? (T)_serviceProvider.GetService(serviceType)
			: (T)(_serviceProvider as IKeyedServiceProvider)?.GetKeyedService(typeof(T), name);

	/// <summary>Whether a name is registered, in the map or as a factory of the provider.</summary>
	/// <param name="name">The name.</param>
	public bool ContainsKey(string name)
		=> _serviceMap.ContainsKey(name) || (_serviceProvider.GetService<IServiceProviderIsKeyedService>()?.IsKeyedService(typeof(T), name) ?? false);
}

