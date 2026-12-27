// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sphere10.Framework.Application;
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// Registers the forms module with an application that draws forms. The module is opt-in. A host that uses forms calls
/// <see cref="UseFormServices"/> on the Framework builder, or <see cref="AddFormServices"/> on its own service collection, and then names
/// its data sources and shared validation rules with the members of <see cref="FormServicesExtensions"/>. A host that also accepts
/// submissions into the module's stores calls <see cref="UseFormProcessor"/> or <see cref="AddFormProcessor"/> instead.
/// </summary>
public static class FormRenderingServicesExtensions {

	/// <summary>Registers the forms services with the application the builder starts.</summary>
	/// <param name="builder">The Framework builder.</param>
	public static Sphere10FrameworkBuilder UseFormServices(this Sphere10FrameworkBuilder builder) {
		Guard.ArgumentNotNull(builder, nameof(builder));
		return builder.AddServices(services => services.AddFormServices());
	}

	/// <summary>Registers the forms services and the shared processor with the application the builder starts.</summary>
	/// <param name="builder">The Framework builder.</param>
	public static Sphere10FrameworkBuilder UseFormProcessor(this Sphere10FrameworkBuilder builder) {
		Guard.ArgumentNotNull(builder, nameof(builder));
		return builder.AddServices(services => services.AddFormProcessor());
	}

	/// <summary>
	/// Registers what <see cref="FormServicesExtensions.AddFormDataServices"/> registers, the message texts, the binder, the validator and the
	/// data source providers, and with them the <see cref="FormContentMapper"/>, the form preparer (also as an <see cref="IVisualNodePreparer"/>),
	/// the <see cref="FormContentWriter"/> and the <see cref="VisualPagePreparer"/>, each unless the host registered its own. That is all a host
	/// needs to read, bind, check, prepare and draw forms. It registers no <see cref="FormProcessor"/>, which <see cref="AddFormProcessor"/>
	/// adds for a host that has the stores a processor needs.
	/// </summary>
	/// <param name="services">The service collection.</param>
	public static IServiceCollection AddFormServices(this IServiceCollection services) {
		Guard.ArgumentNotNull(services, nameof(services));
		services.AddFormDataServices();

		// The services a host may replace by registering its own first.
		services.TryAddSingleton<FormContentMapper>();
		services.TryAddSingleton<FormPreparer>();
		services.TryAddSingleton(provider => new FormContentWriter(provider.GetService<ThemeCatalog>()) { Mapper = provider.GetRequiredService<FormContentMapper>() });
		services.TryAddEnumerable(ServiceDescriptor.Singleton<IVisualNodePreparer, FormPreparer>(provider => provider.GetRequiredService<FormPreparer>()));
		services.TryAddSingleton(provider => new VisualPagePreparer(provider.GetServices<IVisualNodePreparer>()));
		return services;
	}

	/// <summary>
	/// Registers what <see cref="AddFormServices"/> registers and the shared <see cref="FormProcessor"/>, unless the host registered its own.
	/// The processor needs a definition store, a submission store and a file store, which are the host's to register, so a host without
	/// them calls <see cref="AddFormServices"/> and is never asked for them.
	/// </summary>
	/// <param name="services">The service collection.</param>
	public static IServiceCollection AddFormProcessor(this IServiceCollection services) {
		Guard.ArgumentNotNull(services, nameof(services));
		services.AddFormServices();
		services.AddFormDataProcessor();
		return services;
	}
}
