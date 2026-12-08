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
/// Enables help for an application. Without one of these calls, or an <see cref="IHelpServices"/> the application registers itself (such
/// as the WinForms CHM provider), no help service is registered and the platforms hide their help commands.
/// </summary>
public static class HelpServicesExtensions {

	/// <summary>Registers <see cref="StandardHelpServices"/>, which opens the product website, unless the application registers its own help.</summary>
	public static Sphere10FrameworkBuilder UseHelpServices(this Sphere10FrameworkBuilder builder) {
		Guard.ArgumentNotNull(builder, nameof(builder));
		return builder.AddServices(services => services.AddHelpServices());
	}

	/// <summary>Registers <see cref="StandardHelpServices"/> as the <see cref="IHelpServices"/> unless one is registered already.</summary>
	public static IServiceCollection AddHelpServices(this IServiceCollection services) {
		Guard.ArgumentNotNull(services, nameof(services));
		services.TryAddTransient<IHelpServices, StandardHelpServices>();
		return services;
	}
}
