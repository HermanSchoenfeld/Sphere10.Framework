// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Microsoft.AspNetCore.Components;

namespace Sphere10.Framework.Utils.BlazorTester;

// From .NET 9 the host maps fingerprinted static assets and an import map; .NET 8 serves the same files at their own paths.
public partial class App {

	private string Asset(string path) =>
#if NET9_0_OR_GREATER
		Assets[path];
#else
		path;
#endif

	private static RenderFragment ImportMapTag => builder => {
#if NET9_0_OR_GREATER
		builder.OpenComponent<Microsoft.AspNetCore.Components.ImportMap>(0);
		builder.CloseComponent();
#endif
	};
}
