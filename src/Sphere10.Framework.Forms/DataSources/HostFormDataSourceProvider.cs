// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// The <c>host</c> provider, which is the default. Its rows come from the data source of options that the host registered under the
/// source's name, or under the declaration's <c>source</c> when it names another. Any data source and decorator serves, such as a
/// list, a query with real parameters, a projection of a repository or a polling source.
/// </summary>
public class HostFormDataSourceProvider : IFormDataSourceProvider {
	private readonly IServiceProvider _services;

	/// <summary>Creates the provider.</summary>
	/// <param name="services">The services whose named registrations hold the host's data sources.</param>
	public HostFormDataSourceProvider(IServiceProvider services) {
		Guard.ArgumentNotNull(services, nameof(services));
		_services = services;
	}

	/// <inheritdoc />
	public IDataSource<Option> CreateDataSource(DataSource declaration, FormValues values) {
		// The host's source is borrowed, so it is returned as it is registered.
		var name = string.IsNullOrWhiteSpace(declaration.Source) ? declaration.Name : declaration.Source;
		return _services.GetNamedService<IDataSource<Option>>(name) ?? throw new InvalidOperationException($"The host has no form data source named '{name}'");
	}
}
