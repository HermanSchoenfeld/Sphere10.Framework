// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Registers the renderer's built-in themes as the last link of the theme provider chain. A host adds this module, and a product adds its
/// themes from its own module with <see cref="ThemeProviderServiceCollectionExtensions.AddThemeProvider"/>.
/// </summary>
public class ModuleConfiguration : ModuleConfigurationBase {

	/// <summary>Registers first, so the built-in themes are the link that every product's link passes on to.</summary>
	public override int Priority => int.MaxValue;

	/// <summary>Starts the theme provider chain with the built-in themes.</summary>
	public override void RegisterComponents(IServiceCollection services) => services.AddThemeProvider(next => new BuiltInThemeProvider(next));
}
