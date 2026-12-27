// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// What every markup editor does whatever its markup: keeping the text and its changes, inserting text and snippets, moving the caret to
/// a problem, listing what its build step returns and deciding what the preview shows. The build step is a sample one that answers by
/// the text it is given. Only the tests that read the preview back need the browser engine.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class MarkupEditorTests {

	/// <summary>The text is read back as it was set, with the line breaks it came with, before and after the editor is on screen.</summary>
	[TestCase("first\r\n\tsecond\r\nthird")]
	[TestCase("first\n\tsecond\nthird")]
	[TestCase("one line with a\ttab")]
	[TestCase("")]
	public void TheTextIsReadBackAsItWasSet(string text) => VisualRendererTestHost.Run(async owner => {
		// The edit control keeps one character for a line break, which the editor hides from its host
		using var editor = new MarkupEditorBase { MarkupText = text };
		Assert.That(editor.MarkupText, Is.EqualTo(text));
		Assert.That(editor.HasChanges, Is.False);
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		Assert.That(editor.MarkupText, Is.EqualTo(text));
		Assert.That(editor.HasChanges, Is.False);
	});

	/// <summary>A text without a line break gets those of Windows when the author adds one.</summary>
	[Test]
	public void ATextWithoutLineBreaksGetsThoseOfWindows() => VisualRendererTestHost.Run(async owner => {
		// The inserted text is written with a line feed alone
		using var editor = new MarkupEditorBase { MarkupText = "ab" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		editor.MoveCaret(1, 2);
		editor.InsertText("\n");
		Assert.That(editor.MarkupText, Is.EqualTo("a\r\nb"));
	});

	/// <summary>Setting the text loads it: nothing is changed, nothing can be undone, the caret is at the start and the host is told.</summary>
	[TestCase(false)]
	[TestCase(true)]
	public void SettingTheTextLoadsIt(bool onScreen) => VisualRendererTestHost.Run(async owner => {
		// An editor with an edit of the author, on screen or not yet
		using var editor = new MarkupEditorBase { MarkupText = "old" };
		if (onScreen) {
			await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
			editor.MoveCaret(1, 4);
			editor.InsertText(" text");
			Assert.That(editor.CanUndo, Is.True);
		}
		var changes = 0;
		editor.MarkupChanged += () => changes++;
		editor.MarkupText = "new\ntext";

		// The new text is the accepted one
		Assert.That(editor.MarkupText, Is.EqualTo("new\ntext"));
		Assert.That(editor.HasChanges, Is.False);
		Assert.That(editor.CanUndo, Is.False);
		Assert.That(changes, Is.EqualTo(1));
		if (onScreen) {
			Assert.That(editor.CaretLine, Is.EqualTo(1));
			Assert.That(editor.CaretColumn, Is.EqualTo(1));
		}
	});

	/// <summary>An edit is a change until the host accepts it, and taking an accepted edit back is a change again.</summary>
	[Test]
	public void AnEditIsAChangeUntilItIsAccepted() => VisualRendererTestHost.Run(async owner => {
		// The author adds a word
		using var editor = new MarkupEditorBase { MarkupText = "saved" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		var changes = 0;
		editor.MarkupChanged += () => changes++;
		editor.MoveCaret(1, 6);
		editor.InsertText(" more");
		Assert.That(editor.HasChanges, Is.True);
		Assert.That(changes, Is.EqualTo(1));

		// The host saves the text, and the author then takes the word back
		editor.AcceptChanges();
		Assert.That(editor.HasChanges, Is.False);
		editor.Undo();
		Assert.That(editor.MarkupText, Is.EqualTo("saved"));
		Assert.That(editor.HasChanges, Is.True);
		Assert.That(changes, Is.EqualTo(2));
	});

	/// <summary>Inserted text goes to the caret, or takes the place of the selection, leaves the caret behind it and can be undone and redone.</summary>
	[Test]
	public void InsertedTextGoesToTheCaretAndCanBeUndone() => VisualRendererTestHost.Run(async owner => {
		// At the caret, across a line break
		using var editor = new MarkupEditorBase { MarkupText = "one\ntwo" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		editor.MoveCaret(2, 2);
		editor.InsertText("<A>\n\t<B>");
		Assert.That(editor.MarkupText, Is.EqualTo("one\nt<A>\n\t<B>wo"));
		Assert.That(editor.CaretLine, Is.EqualTo(3));
		Assert.That(editor.CaretColumn, Is.EqualTo(5));

		// The author takes it back and makes it again
		editor.Undo();
		Assert.That(editor.MarkupText, Is.EqualTo("one\ntwo"));
		Assert.That(editor.CanRedo, Is.True);
		editor.Redo();
		Assert.That(editor.MarkupText, Is.EqualTo("one\nt<A>\n\t<B>wo"));

		// In place of the selection
		editor.MarkupText = "one two three";
		VisualRendererTestHost.Find<RichTextBox>(editor).Select(4, 3);
		editor.InsertText("2");
		Assert.That(editor.MarkupText, Is.EqualTo("one 2 three"));
		Assert.That(editor.CaretColumn, Is.EqualTo(6));
	});

	/// <summary>A read-only editor refuses insertion, and its commands say why they are not available.</summary>
	[Test]
	public void AReadOnlyEditorRefusesInsertion() => VisualRendererTestHost.Run(async owner => {
		// The host may still set the text
		using var editor = new MarkupEditorBase { MarkupText = "fixed", ReadOnly = true, Snippets = [new MarkupEditorSnippet("Heading", "<Heading />")] };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		Assert.That(() => editor.InsertText("more"), Throws.InvalidOperationException.With.Message.Contains("read-only"));
		Assert.That(editor.MarkupText, Is.EqualTo("fixed"));
		editor.MarkupText = "set by the host";
		Assert.That(editor.MarkupText, Is.EqualTo("set by the host"));

		// Insert, Undo and Redo are disabled and name the reason
		var commands = editor.Controls.OfType<ToolStrip>().Single(strip => strip is not StatusStrip).Items;
		foreach (var name in new[] { "_insertButton", "_undoButton", "_redoButton" }) {
			Assert.That(commands[name].Enabled, Is.False, name);
			Assert.That(commands[name].ToolTipText, Does.Contain("read-only"), name);
		}
	});

	/// <summary>The caret goes to a line and column, and a place outside the text becomes the nearest place inside it.</summary>
	[TestCase(2, 3, 2, 3)]
	[TestCase(1, 1, 1, 1)]
	[TestCase(2, 6, 2, 6)]
	[TestCase(2, 99, 2, 6)]
	[TestCase(99, 99, 3, 4)]
	[TestCase(99, 1, 3, 1)]
	[TestCase(0, 0, 1, 1)]
	[TestCase(-4, 2, 1, 2)]
	public void TheCaretIsMovedToAPlaceInsideTheText(int line, int column, int expectedLine, int expectedColumn) => VisualRendererTestHost.Run(async owner => {
		// Three lines, of which the second begins with a tab that counts as one column
		using var editor = new MarkupEditorBase { MarkupText = "one\r\n\ttwo2\r\nsix" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		editor.MoveCaret(line, column);
		Assert.That(editor.CaretLine, Is.EqualTo(expectedLine));
		Assert.That(editor.CaretColumn, Is.EqualTo(expectedColumn));
		Assert.That(editor.Controls.OfType<StatusStrip>().Single().Items["_caretLabel"].Text, Is.EqualTo($"Ln {expectedLine}, Col {expectedColumn}"));
	});

	/// <summary>
	/// What the build step returns is listed with severity, line, column and message, counted in the status line and given to the host.
	/// Activating a problem in the list moves the caret to its place, and a problem without a place leaves the caret where it is.
	/// </summary>
	[Test]
	public void ProblemsAreListedAndActivatingOneMovesTheCaretThere() => VisualRendererTestHost.Run(async owner => {
		// The sample step finds one error and two warnings in this text
		using var editor = new SampleEditor { MarkupText = "problems\nsecond line\nthird line" };
		var changes = 0;
		editor.ProblemsChanged += () => changes++;
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		Assert.That(changes, Is.EqualTo(1));
		Assert.That(editor.Problems, Is.EqualTo(SampleEditor.SampleProblems));
		Assert.That(editor.HasErrors, Is.True);

		// The list shows a row for each, and the status line counts them
		var list = VisualRendererTestHost.Find<ListView>(editor);
		var rows = list.Items.Cast<ListViewItem>().Select(row => string.Join("|", row.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(cell => cell.Text))).ToArray();
		Assert.That(rows, Is.EqualTo(new[] { "Warning|1|4|An early remark", "Error|2|8|A mistake on the second line", "Warning|||A remark about the whole text" }));
		Assert.That(editor.Controls.OfType<StatusStrip>().Single().Items["_problemsLabel"].Text, Is.EqualTo("1 error, 2 warnings"));

		// Activation, which a double click or the Enter key causes, moves the caret to the problem
		var activate = typeof(ListView).GetMethod("OnItemActivate", BindingFlags.Instance | BindingFlags.NonPublic);
		list.Items[1].Selected = true;
		activate.Invoke(list, [EventArgs.Empty]);
		Assert.That(editor.CaretLine, Is.EqualTo(2));
		Assert.That(editor.CaretColumn, Is.EqualTo(8));
		list.Items[1].Selected = false;
		list.Items[2].Selected = true;
		activate.Invoke(list, [EventArgs.Empty]);
		Assert.That(editor.CaretLine, Is.EqualTo(2));
		Assert.That(editor.CaretColumn, Is.EqualTo(8));

		// A host moves to a problem it found itself in the same way
		editor.GoToProblem(new MarkupEditorProblem(LogLevel.Warning, 3, 0, "Found by the host"));
		Assert.That(editor.CaretLine, Is.EqualTo(3));
		Assert.That(editor.CaretColumn, Is.EqualTo(1));
	});

	/// <summary>The problems are those of the text once a refresh has completed, and a text without problems empties the list.</summary>
	[Test]
	public void ARefreshReplacesTheProblems() => VisualRendererTestHost.Run(async owner => {
		// The author removes what the sample step objects to
		using var editor = new SampleEditor { MarkupText = "problems" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		Assert.That(editor.Problems, Has.Length.EqualTo(3));
		editor.MarkupText = "fine";
		await editor.RefreshPreviewAsync();
		Assert.That(editor.Problems, Is.Empty);
		Assert.That(editor.HasErrors, Is.False);
		Assert.That(VisualRendererTestHost.Find<ListView>(editor).Items, Is.Empty);
		Assert.That(editor.Controls.OfType<StatusStrip>().Single().Items["_problemsLabel"].Text, Is.EqualTo("No problems"));
	});

	/// <summary>The array of problems is the caller's own, so changing it changes nothing in the editor.</summary>
	[Test]
	public void TheProblemsAreGivenAsACopy() => VisualRendererTestHost.Run(async owner => {
		// The caller empties its copy, and the editor still has every problem
		using var editor = new SampleEditor { MarkupText = "problems" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		Array.Clear(editor.Problems);
		Assert.That(editor.Problems, Has.Length.EqualTo(3));
		Assert.That(editor.Problems, Has.None.Null);
	});

	/// <summary>The editor keeps a list of its own, so a build step that goes on using the array it returned changes nothing in the editor.</summary>
	[Test]
	public void TheProblemsAreKeptApartFromTheArrayOfTheBuildStep() => VisualRendererTestHost.Run(async owner => {
		// The step empties the array it returned
		using var editor = new SampleEditor { MarkupText = "kept" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		editor.EmptyKept();
		Assert.That(editor.Problems, Has.Length.EqualTo(1));
		Assert.That(editor.Problems, Has.None.Null);
	});

	/// <summary>A build step that throws is listed as one error without a place, and the refresh itself does not fail.</summary>
	[Test]
	public void ABuildStepThatFailsIsListedAsOneError() => VisualRendererTestHost.Run(async owner => {
		// The sample step throws for this text
		using var editor = new SampleEditor { MarkupText = "throw" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		await editor.RefreshPreviewAsync();
		Assert.That(editor.Problems, Has.Length.EqualTo(1));
		Assert.That(editor.Problems[0].Severity, Is.EqualTo(LogLevel.Error));
		Assert.That(editor.Problems[0].Line, Is.Zero);
		Assert.That(editor.Problems[0].Column, Is.Zero);
		Assert.That(editor.Problems[0].Message, Is.EqualTo("The preview could not be built. The sample step failed."));
		Assert.That(editor.HasErrors, Is.True);
		Assert.That(editor.IsPreviewCurrent, Is.False);
	});

	/// <summary>
	/// A result for a text the author has changed since is dropped, so the list never shows the problems of a text that is gone.
	/// </summary>
	[Test]
	public void AResultForATextTheAuthorChangedSinceIsDropped() => VisualRendererTestHost.Run(async owner => {
		// The step is held while it reads a text with problems, and the pause after typing is longer than the test
		using var editor = new SampleEditor { MarkupText = "fine", PreviewDelay = 600000 };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		editor.MarkupText = "hold problems";
		var refreshing = editor.RefreshPreviewAsync();
		await VisualRendererTestHost.WaitUntilAsync(() => editor.Built.Contains("hold problems"), "the step read the held text");

		// The author types on, and the held step then returns
		editor.MoveCaret(1, 1);
		editor.InsertText("no longer ");
		editor.Release();
		await refreshing;
		Assert.That(editor.Problems, Is.Empty);

		// The refresh of the text as it is now lists its problems
		await editor.RefreshPreviewAsync();
		Assert.That(editor.Problems, Has.Length.EqualTo(3));
	});

	/// <summary>A refresh ends with its token and with the editor, and an editor that is gone refuses a new one.</summary>
	[Test]
	public void ARefreshEndsWithItsTokenAndWithTheEditor() => VisualRendererTestHost.Run(async owner => {
		// A token that is already cancelled
		var editor = new SampleEditor { MarkupText = "fine", PreviewDelay = 600000 };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		using var cancelled = new CancellationTokenSource();
		cancelled.Cancel();
		await Assert.ThatAsync(() => editor.RefreshPreviewAsync(cancelled.Token), Throws.InstanceOf<OperationCanceledException>());

		// A token that is cancelled while the step runs
		using var cancellation = new CancellationTokenSource();
		editor.MarkupText = "hold";
		var refreshing = editor.RefreshPreviewAsync(cancellation.Token);
		await VisualRendererTestHost.WaitUntilAsync(() => editor.Built.Contains("hold"), "the step read the held text");
		cancellation.Cancel();
		await Assert.ThatAsync(() => refreshing, Throws.InstanceOf<OperationCanceledException>());

		// The editor is disposed while the step runs
		refreshing = editor.RefreshPreviewAsync();
		editor.Dispose();
		await Assert.ThatAsync(() => refreshing, Throws.InstanceOf<OperationCanceledException>());
		await Assert.ThatAsync(() => editor.RefreshPreviewAsync(), Throws.TypeOf<ObjectDisposedException>());
		editor.Release();
	});

	/// <summary>
	/// The snippets a host offers are listed by name in the Insert drop-down, and choosing one inserts its text at the caret. Without
	/// snippets the command is absent.
	/// </summary>
	[Test]
	public void SnippetsAreListedInTheInsertDropDownAndInserted() => VisualRendererTestHost.Run(async owner => {
		// Without snippets there is no Insert command
		using var editor = new MarkupEditorBase { MarkupText = "<Page>\n</Page>" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		var insert = (ToolStripDropDownButton)editor.Controls.OfType<ToolStrip>().Single(strip => strip is not StatusStrip).Items["_insertButton"];
		Assert.That(insert.Available, Is.False);

		// The host offers two, one of which has an ampersand in its name
		editor.Snippets = [new MarkupEditorSnippet("Heading", "<Heading level=\"2\"></Heading>"), new MarkupEditorSnippet("Terms & Conditions", "{Terms}")];
		Assert.That(insert.Available, Is.True);
		Assert.That(insert.Enabled, Is.True);
		Assert.That(insert.DropDownItems.Cast<ToolStripItem>().Select(item => item.Text), Is.EqualTo(new[] { "Heading", "Terms && Conditions" }));

		// Choosing one inserts its text where the caret is, as an edit the author can undo
		editor.MoveCaret(1, 7);
		insert.DropDownItems[1].PerformClick();
		Assert.That(editor.MarkupText, Is.EqualTo("<Page>{Terms}\n</Page>"));
		Assert.That(editor.HasChanges, Is.True);
		editor.Undo();
		Assert.That(editor.MarkupText, Is.EqualTo("<Page>\n</Page>"));

		// Taking the snippets away takes the command away
		editor.Snippets = null;
		Assert.That(editor.Snippets, Is.Empty);
		Assert.That(insert.Available, Is.False);
		Assert.That(insert.DropDownItems, Is.Empty);
	});

	/// <summary>The Insert drop-down shows the symbol of a snippet that has one, and releases it with the snippet's item.</summary>
	[Test]
	public void ASnippetWithASymbolShowsItInTheInsertDropDown() {
		// A snippet has no symbol unless its host gives it one, and then its item has no image
		using var editor = new MarkupEditorBase();
		Assert.That(new MarkupEditorSnippet("Heading", "<Heading />").Symbol, Is.EqualTo('\0'));
		Assert.That(new MarkupEditorSnippet("Heading", "<Heading />"), Is.EqualTo(new MarkupEditorSnippet("Heading", "<Heading />")));
		editor.Snippets = [new MarkupEditorSnippet("Heading", "<Heading />"), new MarkupEditorSnippet("Date", "<DateBox />") { Symbol = '\uE787' }];
		var insert = (ToolStripDropDownButton)editor.Controls.OfType<ToolStrip>().Single(strip => strip is not StatusStrip).Items["_insertButton"];
		var items = insert.DropDownItems.Cast<ToolStripItem>().ToArray();

		Assert.That(items[0].Image, Is.Null);
		Assert.That(items[1].Image, Is.Not.Null);

		// The items of the snippets before are released with their images
		var image = items[1].Image;
		editor.Snippets = [];
		Assert.That(() => image.Width, Throws.ArgumentException, "A released image no longer has a size.");
	}

	/// <summary>A snippet needs a name and a text, and the editor keeps a copy of the array it is given.</summary>
	[Test]
	public void SnippetsAreCheckedAndCopied() {
		// No window is needed
		using var editor = new MarkupEditorBase();
		Assert.That(() => editor.Snippets = [new MarkupEditorSnippet(null, "text")], Throws.ArgumentException);
		Assert.That(() => editor.Snippets = [new MarkupEditorSnippet("Name", null)], Throws.ArgumentException);
		Assert.That(() => editor.Snippets = [null], Throws.ArgumentException);
		Assert.That(editor.Snippets, Is.Empty);

		// The host changes its own array afterwards
		var offered = new[] { new MarkupEditorSnippet("One", "1"), new MarkupEditorSnippet("Two", "2") };
		editor.Snippets = offered;
		offered[0] = new MarkupEditorSnippet("Changed", "0");
		Array.Clear(editor.Snippets);
		Assert.That(editor.Snippets.Select(snippet => snippet.Name), Is.EqualTo(new[] { "One", "Two" }));
	}

	/// <summary>Undo and Redo follow the author's history and say what they wait for while there is nothing to take back or make again.</summary>
	[Test]
	public void UndoAndRedoFollowTheHistory() => VisualRendererTestHost.Run(async owner => {
		// A text as it was loaded has no history
		using var editor = new MarkupEditorBase { MarkupText = "text" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		var commands = editor.Controls.OfType<ToolStrip>().Single(strip => strip is not StatusStrip).Items;
		Assert.That(commands["_undoButton"].Enabled, Is.False);
		Assert.That(commands["_undoButton"].ToolTipText, Does.Contain("no change to undo"));
		Assert.That(commands["_redoButton"].Enabled, Is.False);
		Assert.That(commands["_redoButton"].ToolTipText, Does.Contain("no change was undone"));

		// An edit can be taken back with the command, and then made again
		editor.InsertText("more ");
		Assert.That(commands["_undoButton"].Enabled, Is.True);
		commands["_undoButton"].PerformClick();
		Assert.That(editor.MarkupText, Is.EqualTo("text"));
		Assert.That(commands["_undoButton"].Enabled, Is.False);
		Assert.That(commands["_redoButton"].Enabled, Is.True);
		commands["_redoButton"].PerformClick();
		Assert.That(editor.MarkupText, Is.EqualTo("more text"));
	});

	/// <summary>A host with a tool bar of its own hides the editor's tool strip.</summary>
	[Test]
	public void TheToolStripCanBeHidden() => VisualRendererTestHost.Run(async owner => {
		// The strip is shown unless the host says otherwise
		using var editor = new MarkupEditorBase();
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		var strip = editor.Controls.OfType<ToolStrip>().Single(candidate => candidate is not StatusStrip);
		Assert.That(strip.Visible, Is.True);
		editor.ShowToolStrip = false;
		Assert.That(strip.Visible, Is.False);
		Assert.That(editor.ShowToolStrip, Is.False);
	});

	/// <summary>
	/// Without a browser engine the editor still edits and lists problems, and says in its view and its status line that there is no
	/// preview. Here the engine cannot start because no framework is started to name its data folder.
	/// </summary>
	[Test]
	public void WithoutAnEngineTheEditorStillListsProblems() => VisualRendererTestHost.Run(async owner => {
		// The first preview asks for the engine, since this text gives a document as well as a warning
		using var editor = new SampleEditor { MarkupText = "a remark" };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		await editor.RefreshPreviewAsync();
		Assert.That(editor.Problems, Is.EqualTo(new[] { SampleEditor.SampleProblems[0] }));
		Assert.That(editor.HasErrors, Is.False);
		Assert.That(editor.IsPreviewCurrent, Is.False);
		Assert.That(editor.View.EngineState, Is.EqualTo(VisualRendererEngineState.Unavailable));
		Assert.That(editor.View.EngineProblem, Does.Contain("data folder"));
		Assert.That(
			editor.Controls.OfType<StatusStrip>().Single().Items["_previewLabel"].Text,
			Is.EqualTo("No preview, because the browser engine is not available")
		);
	});

	/// <summary>The preview shows the text as the page it makes, and follows the author a pause after the last keystroke with one build for a burst of edits.</summary>
	[Test]
	public void ThePreviewFollowsTheTextAfterTheAuthorPauses() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The first preview is built when the editor comes on screen
		using var editor = new SampleEditor { MarkupText = "<title>Loaded</title>loaded", PreviewDelay = 300 };
		editor.View.UserDataFolder = VisualRendererTestHost.UserDataFolder;
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		Assert.That(editor.IsPreviewCurrent, Is.True);
		Assert.That(await editor.View.ExecuteScriptAsync("document.title"), Is.EqualTo("\"Loaded\""));
		Assert.That(editor.Controls.OfType<StatusStrip>().Single().Items["_previewLabel"].Text, Is.EqualTo("Preview is current"));

		// Three edits in a row are one burst
		editor.MarkupText = "<title>Typed</title>";
		editor.MoveCaret(1, 21);
		editor.InsertText("a");
		editor.InsertText("b");
		Assert.That(editor.IsPreviewCurrent, Is.False);
		await VisualRendererTestHost.WaitUntilAsync(() => editor.IsPreviewCurrent, "the preview followed the text");
		Assert.That(await editor.View.ExecuteScriptAsync("document.title"), Is.EqualTo("\"Typed\""));
		Assert.That(await editor.View.ExecuteScriptAsync("document.body.innerText"), Is.EqualTo("\"ab\""));
		Assert.That(editor.Built, Is.EqualTo(new[] { "<title>Loaded</title>loaded", "<title>Typed</title>ab" }));
	});

	/// <summary>
	/// A text that gives no document leaves the last good preview in the view and says that the preview is not current. The next text
	/// that gives a document replaces it.
	/// </summary>
	[Test]
	public void ATextWithoutADocumentKeepsTheLastPreview() => VisualRendererTestHost.RunWithEngine(async owner => {
		// A text that gives no document, before any that did, shows nothing
		using var editor = new SampleEditor { MarkupText = "problems", PreviewDelay = 600000 };
		editor.View.UserDataFolder = VisualRendererTestHost.UserDataFolder;
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		Assert.That(editor.View.Document, Is.Null);
		Assert.That(editor.IsPreviewCurrent, Is.False);
		Assert.That(editor.Controls.OfType<StatusStrip>().Single().Items["_previewLabel"].Text, Is.EqualTo("No preview"));

		// A good text is shown
		editor.MarkupText = "<title>Good</title>good";
		await editor.RefreshPreviewAsync();
		Assert.That(editor.IsPreviewCurrent, Is.True);
		var good = editor.View.Document;

		// The author breaks the text, and the good page stays
		editor.MarkupText = "problems again";
		await editor.RefreshPreviewAsync();
		Assert.That(editor.HasErrors, Is.True);
		Assert.That(editor.IsPreviewCurrent, Is.False);
		Assert.That(editor.View.Document, Is.SameAs(good));
		Assert.That(await editor.View.ExecuteScriptAsync("document.title"), Is.EqualTo("\"Good\""));
		Assert.That(
			editor.Controls.OfType<StatusStrip>().Single().Items["_previewLabel"].Text,
			Is.EqualTo("Preview shows the last markup that could be shown")
		);

		// The author mends it
		editor.MarkupText = "<title>Mended</title>mended";
		await editor.RefreshPreviewAsync();
		Assert.That(editor.IsPreviewCurrent, Is.True);
		Assert.That(await editor.View.ExecuteScriptAsync("document.title"), Is.EqualTo("\"Mended\""));
	});

	/// <summary>The files a previewed page refers to come from the provider the host gave the editor.</summary>
	[Test]
	public void ThePreviewReadsItsFilesFromTheHostsProvider() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The page shows a picture by a relative address
		var resources = new RecordingResources { AnswerAll = true };
		using var editor = new MarkupEditorBase { MarkupText = "<title>Picture</title><img src=\"pictures/logo.png\">", Resources = resources };
		editor.View.UserDataFolder = VisualRendererTestHost.UserDataFolder;
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		await editor.RefreshPreviewAsync();
		await VisualRendererTestHost.WaitUntilAsync(() => resources.Asked.Contains("pictures/logo.png"), "the page asked for its picture");
	});

	#region Inner Types

	/// <summary>
	/// An editor whose build step answers by the text it is given: a text with the word problems gets three problems and no document, one
	/// with the word throw fails, one with the word hold waits until it is released, one with the word kept gets one problem in an array the
	/// step keeps, one with the word remark is shown as HTML with a warning, and any other text is shown as HTML without problems.
	/// </summary>
	private sealed class SampleEditor : MarkupEditorBase {

		/// <summary>The problems of a text with the word problems, in the order the step returns them.</summary>
		public static readonly MarkupEditorProblem[] SampleProblems = [
			new(LogLevel.Warning, 1, 4, "An early remark"),
			new(LogLevel.Error, 2, 8, "A mistake on the second line"),
			new(LogLevel.Warning, 0, 0, "A remark about the whole text")
		];

		private readonly SynchronizedList<string> _built = new();
		private readonly MarkupEditorProblem[] _kept = [SampleProblems[0]];
		private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

		/// <summary>The texts the step was given, in order.</summary>
		public string[] Built {
			get {
				// The step adds to the list on a worker thread
				using (_built.EnterReadScope())
					return _built.ToArray();
			}
		}

		/// <summary>Lets every held step go on.</summary>
		public void Release() => _released.TrySetResult();

		/// <summary>Empties the array the step returned for a text with the word kept.</summary>
		public void EmptyKept() => Array.Clear(_kept);

		/// <summary>Answers by the text.</summary>
		protected override async Task<MarkupEditorPreview> BuildPreviewAsync(string text, CancellationToken cancellationToken) {
			// The step runs on a worker thread, so what it records is synchronized
			_built.Add(text);
			if (text.Contains("hold"))
				await _released.Task.WaitAsync(cancellationToken);
			if (text.Contains("throw"))
				throw new InvalidOperationException("The sample step failed.");
			if (text.Contains("problems"))
				return new MarkupEditorPreview(null, SampleProblems);
			if (text.Contains("kept"))
				return new MarkupEditorPreview(null, _kept);
			var shown = await base.BuildPreviewAsync(text, cancellationToken);
			return text.Contains("remark") ? shown with { Problems = [SampleProblems[0]] } : shown;
		}
	}

	#endregion
}
