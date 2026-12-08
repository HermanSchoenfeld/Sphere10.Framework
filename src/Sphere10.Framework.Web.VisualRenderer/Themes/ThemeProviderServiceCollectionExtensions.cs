// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>Builds the theme provider chain in a service collection, one link per module.</summary>
public static class ThemeProviderServiceCollectionExtensions {

	/// <summary>
	/// Puts a link in front of the theme provider chain. <paramref name="createLink"/> receives the chain registered so far, or null for the
	/// first link, and returns the new link, which answers before every link registered earlier.
	/// </summary>
	/// <remarks>
	/// Modules register in descending priority, and the renderer's module has the highest, so its built-in themes are the last link and every
	/// product module's link is asked before them. The chain is created once, when the started Framework first resolves <see cref="IThemeProvider"/>.
	/// </remarks>
	public static IServiceCollection AddThemeProvider(this IServiceCollection services, Func<IThemeProvider, IThemeProvider> createLink) {
		// The new link replaces the chain registered so far and wraps it.
		Guard.ArgumentNotNull(services, nameof(services));
		Guard.ArgumentNotNull(createLink, nameof(createLink));
		var previous = services.LastOrDefault(registration => registration.ServiceType == typeof(IThemeProvider));
		if (previous is null)
			return services.AddSingleton(_ => createLink(null));
		services.Remove(previous);

		// The earlier chain is created the way it was registered, as the next link of the new one.
		return services.AddSingleton(provider => createLink(previous switch {
			{ ImplementationInstance: IThemeProvider instance } => instance,
			{ ImplementationFactory: not null } => (IThemeProvider)previous.ImplementationFactory(provider),
			_ => (IThemeProvider)ActivatorUtilities.CreateInstance(provider, previous.ImplementationType)
		}));
	}
}
