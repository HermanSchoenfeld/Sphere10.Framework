// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// Registers the data services of forms with a service collection: what reads, binds, checks, validates and processes a form. A host that
/// also draws forms calls the Visual Renderer's <c>AddFormServices</c>, which registers these with the preparer and the content writer. A
/// host names its data sources and shared validation rules with the other members.
/// </summary>
public static class FormServicesExtensions {

	/// <summary>
	/// Registers the message texts, the binder, the validator and the <c>list</c>, <c>host</c> and <c>url</c> data source providers, each
	/// unless the host registered its own. That is all a host needs to read, bind, check and validate forms. It registers no
	/// <see cref="FormProcessor"/>, which <see cref="AddFormDataProcessor"/> adds for a host that has the stores a processor needs.
	/// </summary>
	/// <param name="services">The service collection.</param>
	public static IServiceCollection AddFormDataServices(this IServiceCollection services) {
		Guard.ArgumentNotNull(services, nameof(services));

		// The services a host may replace by registering its own first.
		services.TryAddSingleton<FormMessages>();
		services.TryAddSingleton<FormBinder>();
		services.TryAddSingleton<FormValidator>();

		// The providers every form may name. A product adds its own under further names.
		if (!services.HasNamedImplementationFor<IFormDataSourceProvider>(DataSource.ListProvider))
			services.AddNamedSingleton<IFormDataSourceProvider>(DataSource.ListProvider, _ => new ListFormDataSourceProvider());
		if (!services.HasNamedImplementationFor<IFormDataSourceProvider>(DataSource.HostProvider))
			services.AddNamedSingleton<IFormDataSourceProvider>(DataSource.HostProvider, provider => new HostFormDataSourceProvider(provider));
		if (!services.HasNamedImplementationFor<IFormDataSourceProvider>(DataSource.UrlProvider))
			services.AddNamedSingleton<IFormDataSourceProvider>(DataSource.UrlProvider, _ => new UrlFormDataSourceProvider());
		return services;
	}

	/// <summary>
	/// Registers what <see cref="AddFormDataServices"/> registers and the shared <see cref="FormProcessor"/>, unless the host registered
	/// its own. The processor needs a definition store, a submission store and a file store, which are the host's to register, so a
	/// host without them calls <see cref="AddFormDataServices"/> and is never asked for them.
	/// </summary>
	/// <param name="services">The service collection.</param>
	public static IServiceCollection AddFormDataProcessor(this IServiceCollection services) {
		Guard.ArgumentNotNull(services, nameof(services));

		// The processor is built from the binder and the validator of the module, so the module is registered with it.
		services.AddFormDataServices();
		services.TryAddSingleton<FormProcessor>();
		return services;
	}

	/// <summary>Registers a data source of options that forms name as a <c>host</c> source.</summary>
	/// <param name="services">The service collection.</param>
	/// <param name="name">The name forms refer to the source by.</param>
	/// <param name="factory">Creates the source the first time a form needs it.</param>
	public static IServiceCollection AddFormDataSource(this IServiceCollection services, string name, Func<IServiceProvider, IDataSource<Option>> factory) {
		Guard.ArgumentNotNull(services, nameof(services));
		Guard.ArgumentNotNull(factory, nameof(factory));
		services.AddNamedSingleton(name, factory);
		return services;
	}

	/// <summary>Registers a set of validation rules that the fields of any form may name in their <c>validation</c> attribute.</summary>
	/// <param name="services">The service collection.</param>
	/// <param name="rules">The set, registered under its own name.</param>
	public static IServiceCollection AddFormValidationRules(this IServiceCollection services, ValidationRules rules) {
		Guard.ArgumentNotNull(services, nameof(services));
		Guard.ArgumentNotNull(rules, nameof(rules));
		services.AddNamedSingleton<ValidationRules>(rules.Name, _ => rules);
		return services;
	}
}
