// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Data;


namespace Sphere10.Framework.Application;

public class ModuleConfiguration : ModuleConfigurationBase {
	// The token resolvers this start plugged into the formatter, which its end unplugs.
	private ITokenResolver[] _tokenResolvers = Array.Empty<ITokenResolver>();

	// The scope in which this start's object formatter is current, which its end leaves.
	private IDisposable _objectTextFormatterScope;

	public override int Priority => int.MinValue; // last to execute

	public override void RegisterComponents(IServiceCollection serviceCollection) {


		if (!serviceCollection.HasImplementationFor<ISettingsServices>())
			serviceCollection.AddSingleton<ISettingsServices, StandardSettingsServices>();

		if (!serviceCollection.HasImplementationFor<IDuplicateProcessDetector>())
			serviceCollection.AddTransient<IDuplicateProcessDetector, StandardDuplicateProcessDetector>();

		// Help, the usage record and usage tracking are opt-in (UseHelpServices, UseProductUsageServices, UseUsageTracking).
		if (!serviceCollection.HasImplementationFor<IProductInformationProvider>()) {
			// Existing information consumers use the application's selected product services when supplied.
			if (serviceCollection.HasImplementationFor<IProductServicesProvider>())
				serviceCollection.AddSingleton<IProductInformationProvider>(provider => provider.GetRequiredService<IProductServicesProvider>());
			else
				serviceCollection.AddSingleton<IProductInformationProvider, AssemblyAttributesProductInformationProvider>();
		}

		// Aggregate the selected information provider without activating usage or instance services.
		if (!serviceCollection.HasImplementationFor<IProductServicesProvider>())
			serviceCollection.AddSingleton<IProductServicesProvider>(provider => new ProductServicesProvider(provider.GetRequiredService<IProductInformationProvider>(), provider));

		if (!serviceCollection.HasImplementationFor<IProductInstancesCounter>())
			serviceCollection.AddTransient<IProductInstancesCounter, StandardProductInstancesCounter>();

		// The shared asynchronous scheduler, registered as an instance so that the container never disposes it.
		if (!serviceCollection.HasImplementationFor<IScheduler>())
			serviceCollection.AddSingleton<IScheduler>(Scheduler.Asynchronous);

		if (!serviceCollection.HasImplementationFor<IWebsiteLauncher>())
			serviceCollection.AddTransient<IWebsiteLauncher, StandardWebsiteLauncher>();

		// An application without a release server never finds an update; its own adapter takes precedence.
		if (!serviceCollection.HasImplementationFor<IProductUpdateService>())
			serviceCollection.AddTransient<IProductUpdateService, NoOpProductUpdateService>();

		// The release server's updater checks through that service. A platform registers the updater that can install, and a
		// distribution's module (the Windows Store's) replaces it, before this module runs.
		if (!serviceCollection.HasImplementationFor<ProductUpdaterBase>())
			serviceCollection.AddSingleton<ProductUpdaterBase>(provider => new ReleaseServerProductUpdater(provider.GetRequiredService<IProductUpdateService>(), provider.GetService<ILogger>() ?? SystemLog.Logger));

		serviceCollection.AddTransient<ITokenResolver, ApplicationTokenResolver>();
		serviceCollection.AddTransient<ITokenResolver, ProductInformationTokenResolver>();

		// Register settings provider last
		if (!serviceCollection.HasImplementationFor<Local<ISettingsProvider>>()) {
			serviceCollection.AddSingleton(
				new Local<ISettingsProvider>(
					new CachedSettingsProvider(
						new DirectoryFileSettingsProvider(
							Tools.Values.Future.LazyLoad(
								() => Path.Combine(Tools.Text.FormatEx("{UserDataDir}"), Tools.Text.FormatEx("{ProductName}"))
							)
						)
					)
				)
			);
		}

		if (!serviceCollection.HasImplementationFor<Global<ISettingsProvider>>()) {
			serviceCollection.AddSingleton(
				new Global<ISettingsProvider>(
					new CachedSettingsProvider(
						new DirectoryFileSettingsProvider(
							Tools.Values.Future.LazyLoad(
								() => Path.Combine(Tools.Text.FormatEx("{SystemDataDir}"), Tools.Text.FormatEx("{ProductName}"))
							)
						)
					)
				)
			);
		}

		// User secrets live on the container's volume in a container and in the user settings folder elsewhere, unless the host
		// registered its own. Both are created when first asked for, after the settings providers are set
		if (!serviceCollection.HasImplementationFor<IUserSecrets>()) {
			if (ContainerUserSecrets.IsRunningInContainer)
				serviceCollection.AddSingleton<IUserSecrets>(provider => new ContainerUserSecrets(provider.GetService<ILogger>()));
			else
				serviceCollection.AddSingleton<IUserSecrets>(_ => new UserSettingsSecrets());
		}

		// EnsureSystemDataDirGloballyAccessibleInitializer
		if (OperatingSystem.IsWindows() && Sphere10Framework.Instance.Options.HasFlag(Sphere10FrameworkOptions.EnsureSystemDataDirGloballyAccessible)) {
			serviceCollection.AddInitializer<Sphere10.Framework.NET.EnsureSystemDataDirGloballyAccessibleInitializer>();
		}
	}





	public override void OnInitialize(IServiceProvider serviceProvider) {
		base.OnInitialize(serviceProvider);
		if (Tools.Runtime.GetEntryAssembly().TryGetCustomAttributeOfType<AssemblyApplicationSecretAttribute>(false, out var attribute)) {
			EncryptedStringAttribute.ApplicationSharedSecret = attribute.Secret;
		}
		GlobalSettings.Provider = serviceProvider.GetService<Global<ISettingsProvider>>()?.Item;
		UserSettings.Provider = serviceProvider.GetService<Local<ISettingsProvider>>()?.Item;
		// Plug the registered token resolvers into the formatter, after the settings providers they may read.
		_tokenResolvers = serviceProvider.GetServices<ITokenResolver>().ToArray();
		StringFormatter.RegisterResolvers(_tokenResolvers);

		// The product's object formatter, when it registers one, writes every object as text while the Framework runs.
		var formatter = serviceProvider.GetService<ObjectTextFormatter>();
		if (formatter != null)
			_objectTextFormatterScope = ObjectTextFormatter.EnterCurrentScope(formatter);
	}

	public override void OnFinalize(IServiceProvider serviceProvider) {
		// The resolvers and the object formatter answer for this start's product only, so a later start plugs in its own.
		_objectTextFormatterScope?.Dispose();
		_objectTextFormatterScope = null;
		StringFormatter.UnregisterResolvers(_tokenResolvers);
		_tokenResolvers = Array.Empty<ITokenResolver>();
		base.OnFinalize(serviceProvider);
	}

}

