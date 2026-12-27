// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Data.Tests.Forms;

/// <summary>
/// The forms written before the form model moved into <c>Sphere10.Framework.Data</c> read and write as they did: each definition of the
/// corpus, the fixtures, the older definitions, the validation cases and a form of every kind of content, gives the JSON, the XML and the
/// hash that the forms module gave before the move, built from that source. A changed hash would stop every sealed snippet and stored
/// submission from matching its form.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormGoldenCorpusTests {

	/// <summary>The definitions of the corpus with what the forms module wrote for each before the move, by name.</summary>
	public static IEnumerable<TestCaseData> Corpus()
		=> Read().Select(entry => new TestCaseData(entry.Key).SetName("Golden " + entry.Key));

	/// <summary>A definition writes the same JSON, the same XML and the same hash.</summary>
	/// <param name="name">The definition's name in the corpus.</param>
	[TestCaseSource(nameof(Corpus))]
	public void ADefinitionWritesAsItDid(string name) {
		var expected = Read()[name];
		var form = FormMarkup.Read(expected.Input);

		Assert.That(FormMarkup.WriteJson(form).ReplaceLineEndings("\n"), Is.EqualTo(expected.Json));
		Assert.That(FormMarkup.WriteXml(form).ReplaceLineEndings("\n"), Is.EqualTo(expected.Xml));
		Assert.That(form.GetHash(), Is.EqualTo(expected.Hash));
	}

	private static Dictionary<string, Entry> Read()
		=> JsonConvert.DeserializeObject<Dictionary<string, Entry>>(File.ReadAllText(Path.Combine(FormFixtures.Folder, "golden-forms.json")));

	private sealed record Entry(string Input, string Json, string Xml, string Hash);
}
