// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// Where the text of a snippet goes when a markup editor inserts it: laid out as the text around the caret, so that an element put
/// before another stands on a line of its own, and the lines of an element of several lines keep the indent of the caret's line.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class MarkupEditorSnippetTests {
	private const string Markup = "<Form>\n  <Section>\n    <TextBox id=\"Name\" />\n  </Section>\n</Form>";
	private const string List = "<CheckList id=\"Items\">\n  <Option value=\"first\">First</Option>\n</CheckList>";

	/// <summary>An element inserted in the indent of a line, or just before its first text, goes above that text at the line's indent.</summary>
	[TestCase(1, Description = "the caret at the start of the line")]
	[TestCase(3, Description = "the caret inside the indent")]
	[TestCase(5, Description = "the caret before the line's first text")]
	public void AnElementBeforeTheFirstTextOfALineTakesItsOwnLine(int column) {
		var text = new MarkupEditorSnippet("Date Box", "<DateBox id=\"Day\" />").LayOutAt(Markup, 3, column);
		Assert.That(Insert(Markup, 3, column, text), Is.EqualTo("<Form>\n  <Section>\n    <DateBox id=\"Day\" />\n    <TextBox id=\"Name\" />\n  </Section>\n</Form>"));
	}

	/// <summary>Every line of an element of several lines is indented as the line it is inserted on.</summary>
	[Test]
	public void AnElementOfSeveralLinesBeforeTheFirstTextOfALineKeepsTheIndent() {
		var text = new MarkupEditorSnippet("Check List", List).LayOutAt(Markup, 3, 1);
		Assert.That(
			Insert(Markup, 3, 1, text),
			Is.EqualTo("<Form>\n  <Section>\n    <CheckList id=\"Items\">\n      <Option value=\"first\">First</Option>\n    </CheckList>\n    <TextBox id=\"Name\" />\n  </Section>\n</Form>")
		);
	}

	/// <summary>On an empty line, and behind the text of a line, the snippet begins where the caret stands.</summary>
	[Test]
	public void AnElementOnAnEmptyLineOrAfterTextBeginsAtTheCaret() {
		const string Expected = "<CheckList id=\"Items\">\n      <Option value=\"first\">First</Option>\n    </CheckList>";
		var list = new MarkupEditorSnippet("Check List", List);
		Assert.That(list.LayOutAt("<Form>\n  <Section>\n    \n  </Section>\n</Form>", 3, 5), Is.EqualTo(Expected));
		Assert.That(list.LayOutAt(Markup, 3, 27), Is.EqualTo(Expected));
	}

	/// <summary>A tag is text of its line and not an element, so it takes no line of its own.</summary>
	[Test]
	public void ATagGoesWhereTheCaretStands()
		=> Assert.That(new MarkupEditorSnippet("Invoice Total", "{InvoiceTotal}").LayOutAt("  <Paragraph>Total</Paragraph>", 1, 1), Is.EqualTo("{InvoiceTotal}"));

	/// <summary>The markup and the snippet may break their lines with any line break, and the text to insert breaks its with line feeds.</summary>
	[Test]
	public void LineBreaksOfAnyKindAreRead() {
		var text = new MarkupEditorSnippet("Check List", List.Replace("\n", "\r\n")).LayOutAt(Markup.Replace("\n", "\r\n"), 3, 5);
		Assert.That(text, Is.EqualTo("<CheckList id=\"Items\">\n      <Option value=\"first\">First</Option>\n    </CheckList>\n    "));
	}

	/// <summary>A caret outside the text is taken as the nearest place inside it.</summary>
	[Test]
	public void ACaretOutsideTheTextIsBroughtInside() {
		var snippet = new MarkupEditorSnippet("Date Box", "<DateBox id=\"Day\" />");
		Assert.That(snippet.LayOutAt(Markup, 99, 99), Is.EqualTo("<DateBox id=\"Day\" />"));
		Assert.That(snippet.LayOutAt(string.Empty, 0, 0), Is.EqualTo("<DateBox id=\"Day\" />"));
	}

	/// <summary>The editor's InsertSnippet, and the Insert menu of its tool strip, put a snippet at the caret laid out so, and the author can undo it.</summary>
	[Test]
	public void TheEditorInsertsASnippetLaidOutAtTheCaret() => VisualRendererTestHost.Run(async owner => {
		var list = new MarkupEditorSnippet("Check List", List);
		using var editor = new MarkupEditorBase { MarkupText = Markup, Snippets = [list] };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		const string Expected = "<Form>\n  <Section>\n    <CheckList id=\"Items\">\n      <Option value=\"first\">First</Option>\n    </CheckList>\n    <TextBox id=\"Name\" />\n  </Section>\n</Form>";

		editor.MoveCaret(3, 3);
		editor.InsertSnippet(list);
		Assert.That(editor.MarkupText, Is.EqualTo(Expected));
		editor.Undo();
		Assert.That(editor.MarkupText, Is.EqualTo(Markup));

		// The menu's item does the same
		editor.MoveCaret(3, 3);
		var insert = (ToolStripDropDownItem)editor.Controls.OfType<ToolStrip>().Single(strip => strip is not StatusStrip).Items["_insertButton"];
		insert.DropDownItems.Cast<ToolStripItem>().Single().PerformClick();
		Assert.That(editor.MarkupText, Is.EqualTo(Expected));
	});

	// Puts a text into markup at a line and column counted from 1, as the editor does at its caret.
	private static string Insert(string markup, int line, int column, string text) {
		var lines = markup.Split('\n');
		lines[line - 1] = lines[line - 1].Substring(0, column - 1) + text + lines[line - 1].Substring(column - 1);
		return string.Join("\n", lines);
	}
}
