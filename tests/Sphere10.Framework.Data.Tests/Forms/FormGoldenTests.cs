// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms.Tests;

/// <summary>
/// Every form written before the visual model, in XML and in JSON, reads with the same meaning now: its fields are the fields it wrote,
/// its old blocks become the visual blocks that say the same, and what the module writes of it reads back unchanged in either syntax.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormGoldenTests {

	/// <summary>Every fixture: the forms written for these tests in both syntaxes and the SH2 definitions.</summary>
	public static IEnumerable<string> EveryForm
		=> FormFixtures.PairedForms.SelectMany(name => new[] { name + ".xml", name + ".json" }).Concat(FormFixtures.LegacyForms);

	/// <summary>The fixtures written in XML.</summary>
	public static IEnumerable<string> XmlForms => EveryForm.Where(name => name.EndsWith(".xml"));

	/// <summary>A form written now, in either syntax, reads back as the same form in both.</summary>
	[TestCaseSource(nameof(EveryForm))]
	public void WhatIsWrittenNowReadsBackTheSame(string name) {
		// The form as it is read today, written in each syntax and read again.
		var form = FormFixtures.Read(name);
		var json = FormMarkup.WriteJson(form);
		var viaXml = FormMarkup.Read(FormMarkup.WriteXml(form));
		var viaJson = FormMarkup.Read(json);

		// Neither journey changes it.
		Assert.That(FormMarkup.WriteJson(viaXml), Is.EqualTo(json));
		Assert.That(FormMarkup.WriteJson(viaJson), Is.EqualTo(json));
		Assert.That(FormInspector.Inspect(FormMarkup.WriteXml(form)).Problems, Is.Empty);
		Assert.That(FormInspector.Inspect(json).Problems, Is.Empty);
	}

	/// <summary>Turning old shapes into current ones keeps every field as it was written.</summary>
	[TestCaseSource(nameof(XmlForms))]
	public void EveryFieldIsKept(string name) {
		// The form as it was written and as it is read.
		var (written, read) = ReadBothWays(name);

		// The fields are the same, in the same order, with the same values and rules.
		Assert.That(read.GetAllFields().Select(Describe), Is.EqualTo(written.GetAllFields().Select(Describe)));
		Assert.That(read.DataSources.Select(source => source.Name), Is.EqualTo(written.DataSources.Select(source => source.Name)));
		Assert.That(read.Title, Is.EqualTo(written.Title));
		Assert.That(read.Submit?.Text, Is.EqualTo(written.Submit?.Text));
	}

	/// <summary>An old label or link becomes a paragraph that says the same, and one that was always hidden is left out.</summary>
	[TestCaseSource(nameof(XmlForms))]
	public void OldBlocksBecomeParagraphsThatSayTheSame(string name) {
		// The form as it was written and as it is read.
		var (written, read) = ReadBothWays(name);
		var paragraphs = read.GetAllBlocks().OfType<Paragraph>().Select(TextOf).ToArray();

		// What each shown label and link said is said by a paragraph, in the same order, and no old block is left.
		var said = written.GetAllBlocks()
			.Select(block => block switch {
				Label { Display: not FormDisplayPolicy.Hidden } label => label.Text ?? string.Empty,
				HtmlBox { Display: not FormDisplayPolicy.Hidden } link => (string.IsNullOrEmpty(link.Text) ? link.Url : link.Text) ?? string.Empty,
				_ => null
			})
			.Where(text => text != null)
			.ToArray();
		Assert.That(paragraphs.Where(text => said.Contains(text)), Is.EqualTo(said));
		Assert.That(read.GetAllBlocks().Where(block => block is Label or HtmlBox), Is.Empty);
	}

	/// <summary>The same form written in XML and in JSON reads as one form.</summary>
	[TestCaseSource(typeof(FormFixtures), nameof(FormFixtures.PairedForms))]
	public void BothSyntaxesHaveTheSameMeaning(string name)
		=> Assert.That(FormMarkup.WriteJson(FormFixtures.Read(name + ".json")), Is.EqualTo(FormMarkup.WriteJson(FormFixtures.Read(name + ".xml"))));

	// The form as its file wrote it, before old shapes are made current, and as the module reads it.
	private static (Form Written, Form Read) ReadBothWays(string name) {
		var text = FormFixtures.ReadText(name);
		return ((Form)FormMarkup.ReadXml(text, upgrade: false).Root, FormFixtures.Read(name));
	}

	// A field as one line of its kind, identifier, label, value, requirement and rules.
	private static string Describe(Field field)
		=> $"{field.GetType().Name} {field.Id} '{field.Label}' '{field.Value}' {field.Required} {field.Display} [{string.Join(",", (field.Rules ?? []).Select(rule => rule.GetType().Name))}]";

	// The plain text of a paragraph, links included.
	private static string TextOf(TextBlock block) => string.Concat((block.Content ?? []).Select(PlainText));

	private static string PlainText(object item)
		=> item switch {
			string text => text,
			InlineContainer inline => string.Concat((inline.Content ?? []).Select(PlainText)),
			_ => string.Empty
		};
}
