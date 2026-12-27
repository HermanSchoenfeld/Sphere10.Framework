// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;
using TextBox = System.Windows.Forms.TextBox;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// The form designer screen over a store that keeps designs in memory, constructed and never shown: what its caption and commands say
/// about a new, a stored and a changed design, that Save stores what the screen holds and fails with the store's reasons, that Revert
/// drops the changes, that Insert puts a snippet at the caret, that a host's own editor is used, and what the host asks before it
/// closes a changed designer. No test asks for the browser engine.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class FormDesignerScreenTests {
	private const string ToolboxTalk =
		"<Form name=\"toolbox-talk\" title=\"Toolbox Talk\">\n" +
		"  <Section title=\"Talk\">\n" +
		"    <TextBox id=\"Topic\" label=\"Topic\" required=\"true\" />\n" +
		"  </Section>\n" +
		"</Form>";
	private const string HeldOn = "<DateBox id=\"Held\" label=\"Held on\" />\n    ";
	private readonly List<FormDesignerScreen> _screens = [];
	private ServiceProvider _services;

	/// <summary>Registers the forms services as a host does, without a started framework.</summary>
	[SetUp]
	public void RegisterFormServices() => _services = new ServiceCollection().AddFormServices().BuildServiceProvider();

	/// <summary>Releases the screens, none of which asked for the browser engine, and the services.</summary>
	[TearDown]
	public void DisposeScreens() {
		foreach (var screen in _screens) {
			Assert.That(screen.Editor.View.EngineState, Is.EqualTo(VisualRendererEngineState.NotStarted));
			screen.Dispose();
		}
		_screens.Clear();
		_services.Dispose();
	}

	/// <summary>A design that is not stored yet shows as changed until Save stores it, though nothing was typed.</summary>
	[Test]
	public async Task ANewDesignIsAChangeUntilItIsSaved() {
		var store = new MemoryStore();
		var screen = Open(new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk), store);

		Assert.That(screen.Title, Is.EqualTo("Toolbox Talk*"));
		Assert.That(screen.HasChanges, Is.True);
		Assert.That(screen.HasUnsavedChanges, Is.False, "Nothing was typed, so closing the designer loses nothing.");
		Assert.That(screen.StatusText, Is.EqualTo("Not saved yet"));
		Assert.That(Command(screen, "_saveButton").Enabled, Is.True);
		Assert.That(Command(screen, "_revertButton").Enabled, Is.False);
		Assert.That(Command(screen, "_revertButton").ToolTipText, Is.EqualTo("Requires a change"));
		Assert.That(Find<TextBox>(screen, "_nameTextBox").Text, Is.EqualTo("Toolbox Talk"));
		Assert.That(Find<TextBox>(screen, "_descriptionTextBox").Text, Is.EqualTo("Before a shift"));
		Assert.That(screen.Editor.MarkupText, Is.EqualTo(ToolboxTalk));

		await screen.SaveFormAsync();
		Assert.That(store.Saved.Single(), Is.EqualTo(new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk) { Key = 1 }));
		Assert.That(screen.Design, Is.EqualTo(store.Saved.Single()));
		Assert.That(screen.Title, Is.EqualTo("Toolbox Talk"));
		Assert.That(screen.HasChanges, Is.False);
		Assert.That(screen.StatusText, Is.EqualTo("Saved the form 'Toolbox Talk'"));
		Assert.That(Command(screen, "_saveButton").Enabled, Is.False);
		Assert.That(Command(screen, "_saveButton").ToolTipText, Is.EqualTo("Requires a change"));
	}

	/// <summary>A stored design shows as changed once its name, its description or its text is typed in, and Save stores all three.</summary>
	[Test]
	public async Task AStoredDesignSavesWhatWasTyped() {
		var store = new MemoryStore();
		var screen = Open(new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk) { Key = 7 }, store);
		Assert.That(screen.Title, Is.EqualTo("Toolbox Talk"));
		Assert.That(screen.HasChanges, Is.False);
		Assert.That(screen.StatusText, Is.Empty);

		// The caption keeps the stored name, so that a tab does not follow every key
		Find<TextBox>(screen, "_nameTextBox").Text = "  Daily Toolbox Talk ";
		Assert.That(screen.Title, Is.EqualTo("Toolbox Talk*"));
		Assert.That(screen.HasUnsavedChanges, Is.True);
		Find<TextBox>(screen, "_descriptionTextBox").Text = "Every morning";
		screen.Editor.MoveCaret(3, 5);
		screen.Editor.InsertText(HeldOn);
		Assert.That(Command(screen, "_undoButton").Enabled, Is.True);

		await screen.SaveFormAsync();
		var saved = store.Saved.Single();
		Assert.That(saved.Key, Is.EqualTo(7));
		Assert.That(saved.Name, Is.EqualTo("Daily Toolbox Talk"), "The store trims the name, and the screen shows the name as stored.");
		Assert.That(saved.Description, Is.EqualTo("Every morning"));
		Assert.That(saved.Markup, Does.Contain("Held on"));
		Assert.That(Find<TextBox>(screen, "_nameTextBox").Text, Is.EqualTo("Daily Toolbox Talk"));
		Assert.That(screen.Title, Is.EqualTo("Daily Toolbox Talk"));
		Assert.That(screen.HasChanges, Is.False);
		Assert.That(screen.HasUnsavedChanges, Is.False);
	}

	/// <summary>A design the store refuses is not stored. Save fails with every reason, one to a line, and the screen keeps what was typed.</summary>
	[Test]
	public void ARefusedSaveSaysEveryReasonAndKeepsWhatWasTyped() {
		var store = new MemoryStore { Refusal = ["Give the form a name", "Line 3, column 5: The id 'Topic' is used by 2 blocks"] };
		var screen = Open(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk) { Key = 7 }, store);
		Find<TextBox>(screen, "_nameTextBox").Text = string.Empty;

		Assert.That(
			async () => await screen.SaveFormAsync(),
			Throws.InvalidOperationException.With.Message.EqualTo($"Give the form a name{Environment.NewLine}Line 3, column 5: The id 'Topic' is used by 2 blocks")
		);
		Assert.That(store.Saved, Is.Empty);
		Assert.That(Find<TextBox>(screen, "_nameTextBox").Text, Is.Empty);
		Assert.That(screen.HasChanges, Is.True);
		Assert.That(screen.Design.Name, Is.EqualTo("Toolbox Talk"));
	}

	/// <summary>A screen without a store, as on a design surface, says so when it is asked to save.</summary>
	[Test]
	public void ADesignerWithoutAStoreCannotSave() {
		var screen = Open(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk), null);
		Assert.That(async () => await screen.SaveFormAsync(), Throws.InvalidOperationException.With.Message.Contains("store"));
	}

	/// <summary>Revert reads a stored design from its store again, and returns a design that is not stored to what it started from.</summary>
	[Test]
	public async Task RevertDropsWhatWasTyped() {
		// Another author stored a change in the meantime, which Revert reads
		var store = new MemoryStore();
		var stored = Open(new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk) { Key = 7 }, store);
		store.Stored = new FormDesign("Toolbox Talk", "Before every shift", ToolboxTalk) { Key = 7 };
		Find<TextBox>(stored, "_descriptionTextBox").Text = "Typed";
		stored.Editor.MoveCaret(3, 5);
		stored.Editor.InsertText(HeldOn);
		Assert.That(Command(stored, "_revertButton").Enabled, Is.True);

		await stored.RevertFormAsync();
		Assert.That(Find<TextBox>(stored, "_descriptionTextBox").Text, Is.EqualTo("Before every shift"));
		Assert.That(stored.Editor.MarkupText, Is.EqualTo(ToolboxTalk));
		Assert.That(stored.HasChanges, Is.False);
		Assert.That(stored.StatusText, Is.EqualTo("Reverted to the form 'Toolbox Talk' as it was last saved"));

		var started = Open(new FormDesign("New Form", string.Empty, ToolboxTalk), store);
		Find<TextBox>(started, "_nameTextBox").Text = "Typed";
		await started.RevertFormAsync();
		Assert.That(Find<TextBox>(started, "_nameTextBox").Text, Is.EqualTo("New Form"));
		Assert.That(started.HasChanges, Is.True, "It is still not stored.");
		Assert.That(started.HasUnsavedChanges, Is.False);
		Assert.That(started.StatusText, Is.EqualTo("Reverted to the form it started from"));
	}

	/// <summary>Insert lists the editor's snippets and puts the chosen one at the caret, laid out as the text around it.</summary>
	[Test]
	public void InsertOffersTheEditorsSnippetsAndPutsOneAtTheCaret() {
		var screen = Open(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk) { Key = 7 }, new MemoryStore());
		var insert = (ToolStripDropDownItem)Command(screen, "_insertButton");
		Assert.That(insert.DropDownItems.Cast<ToolStripItem>().Select(item => item.Text), Is.EqualTo(FormMarkupSnippets.All.Select(snippet => snippet.Name)));

		screen.Editor.MoveCaret(3, 1);
		insert.DropDownItems.Cast<ToolStripItem>().Single(item => item.Text == "Date Box").PerformClick();
		Assert.That(screen.Editor.MarkupText, Does.Contain("  <Section title=\"Talk\">\n    <DateBox id=\"Date\" label=\"Date\" />\n    <TextBox id=\"Topic\""));
		Assert.That(screen.Title, Is.EqualTo("Toolbox Talk*"));
	}

	/// <summary>Each item of Insert shows the symbol of its snippet, and a product's own image where the product gives one.</summary>
	[Test]
	public void InsertShowsASymbolForEachSnippet() {
		var screen = Open(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk) { Key = 7 }, new MemoryStore());
		var items = ((ToolStripDropDownItem)Command(screen, "_insertButton")).DropDownItems.Cast<ToolStripItem>().ToArray();
		Assert.That(items.Where(item => item.Image == null).Select(item => item.Text), Is.Empty, "Every kind of field has a symbol in the font Windows installs.");
		Assert.That(items.Select(item => item.Image), Is.Unique, "Each item has an image of its own.");

		// The screen asks for the images while it is constructed, so the product's image is there before
		using var mine = new System.Drawing.Bitmap(16, 16);
		BrandedDesigner.DateImage = mine;
		BrandedDesigner.Asked.Clear();
		var branded = new BrandedDesigner(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk) { Key = 7 });
		_screens.Add(branded);
		var brandedItems = ((ToolStripDropDownItem)Command(branded, "_insertButton")).DropDownItems.Cast<ToolStripItem>().ToArray();
		Assert.That(brandedItems.Single(item => item.Text == "Date Box").Image, Is.SameAs(mine));
		Assert.That(brandedItems.Single(item => item.Text == "Time Box").Image, Is.Not.Null.And.Not.SameAs(mine), "A snippet the product has no image for keeps its symbol.");
		Assert.That(BrandedDesigner.Asked, Is.EquivalentTo(FormMarkupSnippets.All.Select(snippet => snippet.Name)));
	}

	/// <summary>The screen shows the design in a designer view, which a screen that lists several designs hosts as well.</summary>
	[Test]
	public void TheScreenHostsADesignerView() {
		var design = new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk) { Key = 7 };
		var screen = Open(design, new MemoryStore());
		var view = Find<FormDesignerView>(screen, "_designer");

		Assert.That(view.Design, Is.EqualTo(design));
		Assert.That(view.Editor, Is.SameAs(screen.Editor));
		Assert.That(view.Dock, Is.EqualTo(DockStyle.Fill));
	}

	/// <summary>A host gives the screen an editor of its own, which inspects a form as the host stores it, and the boxes hold what the host allows.</summary>
	[Test]
	public async Task AHostsOwnEditorAndLimitsAreUsed() {
		var editor = new StrictEditor { Preparer = _services.GetRequiredService<FormPreparer>(), Themes = VisualRendererTestHost.CreateThemes() };
		var screen = new FormDesignerScreen(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk) { Key = 7 }, new MemoryStore(), editor) { NameMaxLength = 40, DescriptionMaxLength = 80 };
		_screens.Add(screen);

		Assert.That(screen.Editor, Is.SameAs(editor));
		Assert.That(editor.Parent, Is.Not.Null);
		Assert.That(editor.ShowToolStrip, Is.False, "The screen's tool bar has the commands.");
		Assert.That(Find<TextBox>(screen, "_nameTextBox").MaxLength, Is.EqualTo(40));
		Assert.That(Find<TextBox>(screen, "_descriptionTextBox").MaxLength, Is.EqualTo(80));

		// The form reads without a problem, and the host's editor refuses it all the same, so it cannot be drawn for a print preview
		Assert.That(await editor.RenderAsync(ToolboxTalk), Is.Null);
		Assert.That(async () => await screen.PrintPreviewAsync(), Throws.InvalidOperationException.With.Message.Contains("errors"));
	}

	/// <summary>The host asks before it closes a designer in which something was typed. Save stores the design, and a refused save keeps the designer open.</summary>
	[Test]
	public async Task TheCloseQuestionNamesTheFormAndSaveStoresIt() {
		var store = new MemoryStore();
		var screen = new AnsweringDesigner(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk) { Key = 7 }, store);
		_screens.Add(screen);
		Assert.That(await screen.AskToCloseAsync(), Is.True);
		Assert.That(screen.Questions, Is.Empty, "A designer without a change closes unasked.");

		Find<TextBox>(screen, "_descriptionTextBox").Text = "Typed";
		screen.Answer = UnsavedChangesAnswer.Cancel;
		Assert.That(await screen.AskToCloseAsync(), Is.False);
		Assert.That(screen.Questions.Single(), Is.EqualTo($"The form 'Toolbox Talk' has changes that are not saved.{Environment.NewLine}{Environment.NewLine}Save the changes, or discard them?"));

		// A refused save is reported, and the designer stays open with what was typed
		store.Refusal = ["Give the form a name"];
		screen.Answer = UnsavedChangesAnswer.Save;
		Assert.That(await screen.AskToCloseAsync(), Is.False);
		Assert.That(screen.Reported.Single(), Does.Contain("Give the form a name"));
		Assert.That(Find<TextBox>(screen, "_descriptionTextBox").Text, Is.EqualTo("Typed"));

		store.Refusal = null;
		Assert.That(await screen.AskToCloseAsync(), Is.True);
		Assert.That(store.Saved.Single().Description, Is.EqualTo("Typed"));

		Find<TextBox>(screen, "_descriptionTextBox").Text = "Typed again";
		screen.Answer = UnsavedChangesAnswer.Discard;
		Assert.That(await screen.AskToCloseAsync(), Is.True);
		Assert.That(store.Saved, Has.Count.EqualTo(1), "Discard stores nothing.");
	}

	/// <summary>A designer is opened for a design, so the application does not open one again when it next starts, and its commands are in one menu.</summary>
	[Test]
	public void ADesignerIsNotRestoredAtStartup() {
		var screen = Open(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk) { Key = 7 }, new MemoryStore());
		Assert.That(screen.CanRestoreAtStartup, Is.False);
		Assert.That(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk).IsStored, Is.False);
		Assert.That(screen.Design.IsStored, Is.True);
	}

	private FormDesignerScreen Open(FormDesign design, IFormDesignStore store) {
		var screen = new FormDesignerScreen(design, store);
		_screens.Add(screen);
		return screen;
	}

	private static ToolStripItem Command(FormDesignerScreen screen, string name) => Find<ToolStrip>(screen, "_toolBar").Items[name];

	private static TControl Find<TControl>(FormDesignerScreen screen, string name)
		where TControl : Control
		=> screen.Controls.Find(name, true).OfType<TControl>().Single();

	// Keeps designs in memory, numbers the ones it stores first and trims their names, and refuses when told to
	private sealed class MemoryStore : IFormDesignStore {
		public List<FormDesign> Saved { get; } = [];

		public string[] Refusal { get; set; }

		public FormDesign Stored { get; set; }

		public Task<Result<FormDesign>> SaveAsync(FormDesign design, CancellationToken cancellationToken) {
			if (Refusal != null)
				return Task.FromResult(Result<FormDesign>.Error(Refusal));
			Stored = design with { Key = design.Key ?? Saved.Count + 1, Name = design.Name.Trim() };
			Saved.Add(Stored);
			return Task.FromResult(Result<FormDesign>.From(Stored));
		}

		public Task<FormDesign> FetchAsync(FormDesign design, CancellationToken cancellationToken) => Task.FromResult(Stored ?? design);
	}

	// An editor of a host that stores no form at all, to show that the screen asks the editor it was given
	private sealed class StrictEditor : FormMarkupEditor {
		protected override FormInspection Inspect(string text) {
			var inspection = base.Inspect(text);
			return inspection with { Problems = [.. inspection.Problems, new FormProblem { Message = "This host stores no forms" }] };
		}
	}

	// A designer of a product that has an image of its own for one snippet, and that records which snippets it was asked for
	private sealed class BrandedDesigner : FormDesignerScreen {
		public BrandedDesigner(FormDesign design) : base(design, null) {
		}

		public static System.Drawing.Image DateImage { get; set; }

		public static List<string> Asked { get; } = [];

		protected override System.Drawing.Image GetSnippetImage(MarkupEditorSnippet snippet, int pixelSize) {
			Asked.Add(snippet.Name);
			return snippet.Name == "Date Box" ? DateImage : null;
		}
	}

	// A designer whose close question and error report are answered and kept here, so no dialog shows
	private sealed class AnsweringDesigner : FormDesignerScreen {
		public AnsweringDesigner(FormDesign design, IFormDesignStore store) : base(design, store) {
		}

		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public UnsavedChangesAnswer Answer { get; set; }

		public List<string> Questions { get; } = [];

		public List<string> Reported { get; } = [];

		public Task<bool> AskToCloseAsync() => ConfirmCloseAsync(CancellationToken.None);

		protected override Task<UnsavedChangesAnswer> AskUnsavedChangesAsync(CancellationToken cancellationToken) {
			Questions.Add(UnsavedChangesText);
			return Task.FromResult(Answer);
		}

		protected override Task ReportActionErrorAsync(string actionName, Exception error) {
			Reported.Add(error.Message);
			return Task.CompletedTask;
		}
	}
}
