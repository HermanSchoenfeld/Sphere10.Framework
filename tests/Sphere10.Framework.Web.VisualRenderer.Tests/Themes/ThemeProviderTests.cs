// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>Covers the chain of theme providers: each link answers for its own themes and passes every other name on.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ThemeProviderTests {

	/// <summary>The started Framework holds the renderer's built-in themes as the whole chain.</summary>
	[Test]
	public void TheRendererModuleStartsTheBuiltInThemes() {
		// The module's link is the chain's only one.
		Assert.That(ThemeCatalog.FrameworkThemes, Is.TypeOf<BuiltInThemeProvider>());
		Assert.That(ThemeCatalog.FrameworkThemes.Next, Is.Null);
		Assert.That(ThemeCatalog.FrameworkThemes.GetThemeNames(), Does.Contain("default").And.Contain(".mermaid"));
	}

	/// <summary>A link answers for its own themes, passes every other name on, and names its own themes with those of the links after it.</summary>
	[Test]
	public void ALinkAnswersForItsThemesAndPassesTheRestOn() {
		// A link in front of the built-in themes holds one theme of its own and one of the same name as a built-in theme.
		var chain = new ExampleThemeProvider(new BuiltInThemeProvider(), ("example", "layout.html", "example layout"), ("default", "paragraph.html", "replaced"));
		Assert.That(Text(chain.ReadTheme("example"), "layout.html"), Is.EqualTo("example layout"));
		Assert.That(chain.ReadTheme("embedded"), Is.EqualTo(new BuiltInThemeProvider().ReadTheme("embedded")));
		Assert.That(chain.ReadTheme("no_such_theme"), Is.Null);

		// The first link that holds a theme supplies all of it.
		Assert.That(chain.ReadTheme("default").Keys, Is.EquivalentTo(new[] { "paragraph.html" }));
		Assert.That(chain.GetThemeNames(), Is.Unique.And.Contain("example").And.Contain("default").And.Contain("embedded"));
	}

	/// <summary>Each registered link wraps the chain registered before it, so the last registration is the chain's first link.</summary>
	[Test]
	public void ARegistrationWrapsTheChainRegisteredBeforeIt() {
		// The renderer's module registers first, and two more links follow.
		var services = new ServiceCollection();
		new ModuleConfiguration().RegisterComponents(services);
		services.AddThemeProvider(next => new ExampleThemeProvider(next, ("first", "layout.html", "first")));
		services.AddThemeProvider(next => new ExampleThemeProvider(next, ("second", "layout.html", "second")));
		using var provider = services.BuildServiceProvider();

		// One registration is left, and its chain runs from the last link to the built-in themes.
		Assert.That(services.Count(registration => registration.ServiceType == typeof(IThemeProvider)), Is.EqualTo(1));
		var chain = provider.GetRequiredService<IThemeProvider>();
		Assert.That(chain.GetThemeNames().Take(2), Is.EqualTo(new[] { "second", "first" }));
		Assert.That(chain.Next.Next, Is.TypeOf<BuiltInThemeProvider>());
		Assert.That(provider.GetRequiredService<IThemeProvider>(), Is.SameAs(chain), "The chain is one service for the process.");
	}

	/// <summary>A catalog renders from the chain it is given, without the started Framework's.</summary>
	[Test]
	public void ACatalogReadsTheChainItIsGiven() {
		// The given link overrides a built-in template.
		var chain = new ExampleThemeProvider(new BuiltInThemeProvider(), ("example", ".config.json", """{"type":"html"}"""), ("example", "paragraph.html", "<p class=\"example\">{text}</p>"));
		var html = new HtmlRenderer(new ThemeCatalog(chain)).RenderSnippet(
			new ParagraphBlock { Text = [new TextInline { Text = "Given chain" }] },
			new RenderOptions { Themes = ["default", "example"] }
		).Html;
		Assert.That(html, Does.Contain("<p class=\"example\">"));
	}

	// The text of a file of a theme.
	private static string Text(IReadOnlyDictionary<string, byte[]> theme, string path) => Encoding.UTF8.GetString(theme[path]);

	#region Inner Types

	// A link that holds the files it is given, each named by its theme and path.
	private sealed class ExampleThemeProvider : ThemeProviderBase {

		private readonly (string Theme, string Path, string Text)[] _files;

		public ExampleThemeProvider(IThemeProvider next, params (string Theme, string Path, string Text)[] files)
			: base(next) {
			_files = files;
		}

		protected override IReadOnlyDictionary<string, byte[]> ReadOwnTheme(string name) {
			// A theme with no files is not this link's.
			var files = _files.Where(file => file.Theme == name).ToDictionary(file => file.Path, file => Encoding.UTF8.GetBytes(file.Text), StringComparer.Ordinal);
			return files.Count == 0 ? null : new ReadOnlyDictionary<string, byte[]>(files);
		}

		protected override IEnumerable<string> GetOwnThemeNames() => _files.Select(file => file.Theme).Distinct();
	}

	#endregion
}
