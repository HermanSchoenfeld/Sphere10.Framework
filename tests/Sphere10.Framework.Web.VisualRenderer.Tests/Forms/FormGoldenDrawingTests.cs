// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// The forms written before the form model moved into <c>Sphere10.Framework.Data</c> are drawn as they were: each definition of the corpus,
/// bound with fixed options for its lists, gives the HTML that the forms module drew before the move, built from that source, or the same
/// refusal.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormGoldenDrawingTests {
	private static readonly ThemeCatalog Themes = new(new BuiltInThemeProvider());

	/// <summary>The definitions of the corpus, by name.</summary>
	public static IEnumerable<TestCaseData> Corpus()
		=> Read().Select(entry => new TestCaseData(entry.Key).SetName("Golden drawing " + entry.Key));

	/// <summary>A definition is drawn as it was.</summary>
	/// <param name="name">The definition's name in the corpus.</param>
	[TestCaseSource(nameof(Corpus))]
	public async Task ADefinitionIsDrawnAsItWas(string name) {
		var expected = Read()[name];
		var collection = new ServiceCollection();
		collection.AddNamedSingleton<IFormDataSourceProvider>(DataSource.UrlProvider, _ => new FixedProvider());
		collection.AddNamedSingleton<IFormDataSourceProvider>(DataSource.HostProvider, _ => new FixedProvider());
		using var services = collection.AddFormServices().BuildServiceProvider();

		string html;
		try {
			var view = await services.GetRequiredService<FormPreparer>().PrepareAsync(FormMarkup.Read(expected.Input), new FormBindContext(), new FormViewOptions { Action = "https://forms.example.test/" });
			html = new HtmlRenderer(Themes).RenderSnippet(view).Html;
		} catch (Exception exception) {
			html = "ERROR " + exception.GetType().Name + ": " + exception.Message;
		}

		Assert.That(html.ReplaceLineEndings("\n"), Is.EqualTo(expected.Html));
	}

	private static Dictionary<string, Entry> Read()
		=> JsonConvert.DeserializeObject<Dictionary<string, Entry>>(System.IO.File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Forms", "golden-forms-html.json")));

	private sealed record Entry(string Input, string Html);

	// The same two options for every list, so that no form fetches anything.
	private sealed class FixedProvider : IFormDataSourceProvider {
		public IDataSource<Option> CreateDataSource(DataSource declaration, FormValues values)
			=> new ListDataSource<Option>([new Option("a", "Alpha"), new Option("b", "Beta")]);
	}
}
