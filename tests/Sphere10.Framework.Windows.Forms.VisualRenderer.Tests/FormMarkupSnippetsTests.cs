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
using System.Threading;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// The pieces of form markup the form editor offers for insertion: that there is one for each kind of field the forms library has,
/// that each one, inserted at the caret of a minimal form, gives a form the inspector finds nothing in, and that the form editor
/// offers them without being told to. No test asks for the browser engine.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class FormMarkupSnippetsTests {
	// A form with one section, whose third line is empty but for the indent a field has there
	private const string MinimalForm = "<Form name=\"snippet\" title=\"Snippet\">\n  <Section title=\"Fields\">\n    \n  </Section>\n</Form>";
	private FormMarkupEditor _editor;

	private static IEnumerable<string> SnippetNames => FormMarkupSnippets.All.Select(snippet => snippet.Name);

	/// <summary>Creates a form editor that holds the minimal form.</summary>
	[SetUp]
	public void CreateEditor() => _editor = new FormMarkupEditor { MarkupText = MinimalForm };

	/// <summary>Releases the editor, which never asked for the browser engine.</summary>
	[TearDown]
	public void DisposeEditor() {
		Assert.That(_editor.View.EngineState, Is.EqualTo(VisualRendererEngineState.NotStarted));
		_editor.Dispose();
	}

	/// <summary>A snippet is named after its element in words and begins with the element, and the form editor offers them all.</summary>
	[Test]
	public void ThereIsASnippetForEveryKindOfFieldAndTheFormEditorOffersThem() {
		// A kind of field is a record of the forms library that is a field and that an author writes. A captcha and a signature are
		// set up by a host and not written field by field
		var kinds = typeof(Field).Assembly.GetTypes()
			.Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(Field)))
			.Select(type => type.Name)
			.Where(name => !name.Contains("Captcha", StringComparison.OrdinalIgnoreCase) && !name.Contains("Signature", StringComparison.OrdinalIgnoreCase))
			.ToArray();

		Assert.That(kinds, Is.Not.Empty);
		Assert.That(FormMarkupSnippets.All.Select(snippet => snippet.Name.Replace(" ", string.Empty)), Is.EquivalentTo(kinds));
		Assert.That(FormMarkupSnippets.All.Select(snippet => snippet.Name), Is.Unique);
		foreach (var snippet in FormMarkupSnippets.All)
			Assert.That(snippet.Text, Does.StartWith($"<{snippet.Name.Replace(" ", string.Empty)} id=\""), snippet.Name);
		Assert.That(_editor.Snippets.Select(snippet => snippet.Name), Is.EqualTo(FormMarkupSnippets.All.Select(snippet => snippet.Name)));
		Assert.That(FormMarkupSnippets.All, Is.Not.SameAs(FormMarkupSnippets.All), "A caller may change the array it is given.");
	}

	/// <summary>Each snippet has a symbol of its own for a menu to show, which is a character of the symbol font Windows installs.</summary>
	[Test]
	public void EverySnippetHasASymbolOfItsOwn() {
		Assert.That(FormMarkupSnippets.All.Select(snippet => snippet.Symbol), Is.Unique);
		foreach (var snippet in FormMarkupSnippets.All)
			Assert.That(snippet.Symbol, Is.InRange('\uE000', '\uF8FF'), $"{snippet.Name} has a symbol in the private use area, where Segoe MDL2 Assets has its symbols.");
	}

	/// <summary>Each snippet alone, inserted where a field of a section stands, reads as a form with that one field and no problem.</summary>
	[TestCaseSource(nameof(SnippetNames))]
	public void ASnippetInsertedInAMinimalFormGivesAFormWithoutAProblem(string name) {
		// The caret stands after the indent of the section's empty line
		var snippet = FormMarkupSnippets.All.Single(candidate => candidate.Name == name);
		_editor.MoveCaret(3, 5);
		_editor.InsertSnippet(snippet);
		var inspection = FormInspector.Inspect(_editor.MarkupText, null);

		Assert.That(inspection.Problems.Select(problem => problem.Message), Is.Empty);
		Assert.That(inspection.Form.GetAllFields().Select(field => field.GetType().Name), Is.EqualTo(new[] { name.Replace(" ", string.Empty) }));
		Assert.That(_editor.HasChanges, Is.True);
	}

	/// <summary>The snippets have identifiers of their own, so one form can hold one of each.</summary>
	[Test]
	public void EverySnippetTogetherGivesOneFormWithoutAProblem() {
		_editor.MoveCaret(3, 5);
		foreach (var snippet in FormMarkupSnippets.All) {
			_editor.InsertSnippet(snippet);
			_editor.InsertText("\n    ");
		}
		var inspection = FormInspector.Inspect(_editor.MarkupText, null);

		Assert.That(inspection.Problems.Select(problem => problem.Message), Is.Empty);
		Assert.That(inspection.Form.GetAllFields().Count(), Is.EqualTo(FormMarkupSnippets.All.Length));
	}
}
