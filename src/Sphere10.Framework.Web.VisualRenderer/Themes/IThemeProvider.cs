// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// A link in the chain of responsibility that supplies the files of named themes. A provider answers for the themes it holds and passes every
/// other name to the next link, so a product adds its themes by putting its provider in front of the renderer's own.
/// </summary>
/// <remarks>
/// The started Sphere10 Framework holds the chain: the renderer's module registers its built-in themes and every later module adds its link with
/// <see cref="ThemeProviderServiceCollectionExtensions.AddThemeProvider"/>. <see cref="ThemeCatalog"/> reads from the chain and overlays a
/// site's own theme files on what it returns.
/// </remarks>
public interface IThemeProvider {

	/// <summary>The link asked for a theme this one does not hold, or null at the end of the chain.</summary>
	IThemeProvider Next { get; }

	/// <summary>Reads the files of the named theme from the first link that holds it, keyed by their path inside the theme, or returns null when no link holds it.</summary>
	IReadOnlyDictionary<string, byte[]> ReadTheme(string name);

	/// <summary>Names every theme that a link of the chain holds, each once.</summary>
	string[] GetThemeNames();
}
