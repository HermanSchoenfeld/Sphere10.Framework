// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// The template of a theme provider link. It answers from its own themes and passes the names it does not hold to the next link; a subclass
/// implements only how it reads its own themes.
/// </summary>
public abstract class ThemeProviderBase : IThemeProvider {

	/// <summary>Creates a link that passes the themes it does not hold to <paramref name="next"/>, or ends the chain when it is null.</summary>
	protected ThemeProviderBase(IThemeProvider next) {
		Next = next;
	}

	/// <summary>The link asked for a theme this one does not hold, or null at the end of the chain.</summary>
	public IThemeProvider Next { get; }

	/// <summary>Reads the files of the named theme from this link when it holds the theme, or else from the rest of the chain.</summary>
	public IReadOnlyDictionary<string, byte[]> ReadTheme(string name) {
		// A link that holds the theme answers, and every other name goes on down the chain.
		Guard.ArgumentNotNullOrWhitespace(name, nameof(name));
		return ReadOwnTheme(name) ?? Next?.ReadTheme(name);
	}

	/// <summary>Names the themes of this link and of the rest of the chain, each once.</summary>
	public string[] GetThemeNames() => GetOwnThemeNames().Union(Next?.GetThemeNames() ?? [], StringComparer.Ordinal).ToArray();

	/// <summary>Reads the files of a theme this link holds, keyed by their path inside the theme, or returns null when it does not hold it.</summary>
	protected abstract IReadOnlyDictionary<string, byte[]> ReadOwnTheme(string name);

	/// <summary>Names the themes this link holds.</summary>
	protected abstract IEnumerable<string> GetOwnThemeNames();
}
