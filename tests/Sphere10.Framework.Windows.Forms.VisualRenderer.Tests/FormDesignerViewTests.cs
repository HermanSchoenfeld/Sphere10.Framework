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
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using TextBox = System.Windows.Forms.TextBox;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// The form designer view, which a screen that lists several designs hosts once and shows one design after another in: what it holds
/// of a new, a stored and a changed design, that it says when its state changes, that Save stores what it holds and returns what was
/// stored, that a refused save keeps what was typed, that Revert drops the changes and that showing another design drops what was
/// typed in the one before with its undo history. No test asks for the browser engine.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class FormDesignerViewTests {
	private const string ToolboxTalk =
		"<Form name=\"toolbox-talk\" title=\"Toolbox Talk\">\n" +
		"  <Section title=\"Talk\">\n" +
		"    <TextBox id=\"Topic\" label=\"Topic\" required=\"true\" />\n" +
		"  </Section>\n" +
		"</Form>";
	private const string SiteWalk = "<Form name=\"site-walk\" title=\"Site Walk\">\n  <Section title=\"Walk\">\n    <CheckBox id=\"Done\" label=\"Done\" />\n  </Section>\n</Form>";
	private const string HeldOn = "<DateBox id=\"Held\" label=\"Held on\" />\n    ";
	private readonly List<FormDesignerView> _views = [];

	/// <summary>Releases the views, none of which asked for the browser engine.</summary>
	[TearDown]
	public void DisposeViews() {
		foreach (var view in _views) {
			Assert.That(view.Editor.View.EngineState, Is.EqualTo(VisualRendererEngineState.NotStarted));
			view.Dispose();
		}
		_views.Clear();
	}

	/// <summary>A view starts with an empty design that is not stored, which a design surface shows, and an editor of the Framework's.</summary>
	[Test]
	public void AViewStartsWithAnEmptyDesign() {
		var view = Create(null);

		Assert.That(view.Design, Is.EqualTo(new FormDesign(string.Empty, string.Empty, string.Empty)));
		Assert.That(view.Editor, Is.Not.Null);
		Assert.That(view.Editor.Parent, Is.Not.Null, "The view shows its editor.");
		Assert.That(view.IsEdited, Is.False);
		Assert.That(view.HasChanges, Is.True, "A design that is not stored is a change until it is saved.");
		Assert.That(view.FormName, Is.Empty);
	}

	/// <summary>A design shows in the boxes and in the editor. A stored one is no change until something is typed, and each change is announced.</summary>
	[Test]
	public void AShownDesignIsAChangeOnceSomethingIsTyped() {
		var view = Create(new MemoryStore());
		var changes = 0;
		view.DesignChanged += () => changes++;

		view.ShowDesign(new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk) { Key = 7 });
		Assert.That(changes, Is.EqualTo(1), "A design that is shown is announced once, when it is all there.");
		Assert.That(Find<TextBox>(view, "_nameTextBox").Text, Is.EqualTo("Toolbox Talk"));
		Assert.That(Find<TextBox>(view, "_descriptionTextBox").Text, Is.EqualTo("Before a shift"));
		Assert.That(view.Editor.MarkupText, Is.EqualTo(ToolboxTalk));
		Assert.That(view.HasChanges, Is.False);
		Assert.That(view.IsEdited, Is.False);

		changes = 0;
		Find<TextBox>(view, "_nameTextBox").Text = "  Daily Toolbox Talk ";
		Assert.That(changes, Is.GreaterThan(0));
		Assert.That(view.IsEdited, Is.True);
		Assert.That(view.HasChanges, Is.True);
		Assert.That(view.FormName, Is.EqualTo("Daily Toolbox Talk"), "The name as it is typed, without the blanks around it.");
		Assert.That(view.Design.Name, Is.EqualTo("Toolbox Talk"), "The design is the one that was shown until Save stores another.");

		Find<TextBox>(view, "_nameTextBox").Text = "Toolbox Talk";
		Assert.That(view.IsEdited, Is.False, "Typing the stored name again leaves no change.");
		changes = 0;
		view.Editor.MoveCaret(3, 5);
		view.Editor.InsertText(HeldOn);
		Assert.That(changes, Is.GreaterThan(0));
		Assert.That(view.IsEdited, Is.True);
	}

	/// <summary>Save stores the name, the description and the text as they are held, returns the design as stored and shows it.</summary>
	[Test]
	public async Task SaveStoresWhatIsHeldAndShowsWhatWasStored() {
		var store = new MemoryStore();
		var view = Create(store);
		view.ShowDesign(new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk));
		Assert.That(view.HasChanges, Is.True);
		Assert.That(view.IsEdited, Is.False);
		Find<TextBox>(view, "_nameTextBox").Text = "  Daily Toolbox Talk ";
		Find<TextBox>(view, "_descriptionTextBox").Text = "Every morning";

		var saved = await view.SaveFormAsync();
		Assert.That(saved, Is.EqualTo(new FormDesign("Daily Toolbox Talk", "Every morning", ToolboxTalk) { Key = 1 }));
		Assert.That(store.Saved.Single(), Is.EqualTo(saved));
		Assert.That(view.Design, Is.EqualTo(saved));
		Assert.That(Find<TextBox>(view, "_nameTextBox").Text, Is.EqualTo("Daily Toolbox Talk"), "The store trims the name, and the view shows the name as stored.");
		Assert.That(view.HasChanges, Is.False);
		Assert.That(view.IsEdited, Is.False);
	}

	/// <summary>A design the store refuses is not stored. Save fails with every reason, one to a line, and the view keeps what was typed.</summary>
	[Test]
	public void ARefusedSaveSaysEveryReasonAndKeepsWhatWasTyped() {
		var store = new MemoryStore { Refusal = ["Give the form a name", "Line 3, column 5: The id 'Topic' is used by 2 blocks"] };
		var view = Create(store);
		view.ShowDesign(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk) { Key = 7 });
		Find<TextBox>(view, "_nameTextBox").Text = string.Empty;

		Assert.That(
			async () => await view.SaveFormAsync(),
			Throws.InvalidOperationException.With.Message.EqualTo($"Give the form a name{Environment.NewLine}Line 3, column 5: The id 'Topic' is used by 2 blocks")
		);
		Assert.That(store.Saved, Is.Empty);
		Assert.That(Find<TextBox>(view, "_nameTextBox").Text, Is.Empty);
		Assert.That(view.IsEdited, Is.True);
		Assert.That(view.Design.Name, Is.EqualTo("Toolbox Talk"));
	}

	/// <summary>A view without a store shows and edits a design, and says so when it is asked to save or to read a stored design again.</summary>
	[Test]
	public void AViewWithoutAStoreCannotSave() {
		var view = Create(null);
		view.ShowDesign(new FormDesign("Toolbox Talk", string.Empty, ToolboxTalk) { Key = 7 });

		Assert.That(async () => await view.SaveFormAsync(), Throws.InvalidOperationException.With.Message.Contains("store"));
		Assert.That(async () => await view.RevertFormAsync(), Throws.InvalidOperationException.With.Message.Contains("store"));
	}

	/// <summary>Revert reads a stored design from its store again, and returns a design that is not stored to the one that was shown.</summary>
	[Test]
	public async Task RevertDropsWhatWasTyped() {
		// Another author stored a change in the meantime, which Revert reads
		var store = new MemoryStore();
		var view = Create(store);
		view.ShowDesign(new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk) { Key = 7 });
		store.Stored = new FormDesign("Toolbox Talk", "Before every shift", ToolboxTalk) { Key = 7 };
		Find<TextBox>(view, "_descriptionTextBox").Text = "Typed";
		view.Editor.MoveCaret(3, 5);
		view.Editor.InsertText(HeldOn);

		await view.RevertFormAsync();
		Assert.That(Find<TextBox>(view, "_descriptionTextBox").Text, Is.EqualTo("Before every shift"));
		Assert.That(view.Editor.MarkupText, Is.EqualTo(ToolboxTalk));
		Assert.That(view.HasChanges, Is.False);

		view.ShowDesign(new FormDesign("New Form", string.Empty, ToolboxTalk));
		Find<TextBox>(view, "_nameTextBox").Text = "Typed";
		await view.RevertFormAsync();
		Assert.That(Find<TextBox>(view, "_nameTextBox").Text, Is.EqualTo("New Form"));
		Assert.That(view.HasChanges, Is.True, "It is still not stored.");
		Assert.That(view.IsEdited, Is.False);
	}

	/// <summary>A stored design that its store no longer has cannot be reverted to, and the view keeps what was typed.</summary>
	[Test]
	public void RevertSaysWhenTheDesignIsNoLongerStored() {
		var store = new MemoryStore { Gone = true };
		var view = Create(store);
		view.ShowDesign(new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk) { Key = 7 });
		Find<TextBox>(view, "_descriptionTextBox").Text = "Typed";

		Assert.That(async () => await view.RevertFormAsync(), Throws.InvalidOperationException.With.Message.EqualTo("The form 'Toolbox Talk' is no longer stored."));
		Assert.That(Find<TextBox>(view, "_descriptionTextBox").Text, Is.EqualTo("Typed"));
	}

	/// <summary>Showing another design drops what was typed in the one before, and its undo history with it, so Undo never brings another form's text back.</summary>
	[Test]
	public void ShowingAnotherDesignDropsWhatWasTypedInTheOneBefore() {
		var view = Create(new MemoryStore());
		view.ShowDesign(new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk) { Key = 7 });
		Find<TextBox>(view, "_descriptionTextBox").Text = "Typed";
		view.Editor.MoveCaret(3, 5);
		view.Editor.InsertText(HeldOn);
		Assert.That(view.Editor.CanUndo, Is.True);

		var other = new FormDesign("Site Walk", "Each week", SiteWalk) { Key = 8 };
		view.ShowDesign(other);
		Assert.That(view.Design, Is.EqualTo(other));
		Assert.That(Find<TextBox>(view, "_nameTextBox").Text, Is.EqualTo("Site Walk"));
		Assert.That(Find<TextBox>(view, "_descriptionTextBox").Text, Is.EqualTo("Each week"));
		Assert.That(view.Editor.MarkupText, Is.EqualTo(SiteWalk));
		Assert.That(view.Editor.CanUndo, Is.False);
		Assert.That(view.IsEdited, Is.False);
		Assert.That(view.HasChanges, Is.False);
		Assert.That(() => view.ShowDesign(null), Throws.ArgumentNullException);
	}

	/// <summary>A host gives the view an editor of its own and the most characters its store keeps of a name and a description.</summary>
	[Test]
	public void AHostsOwnEditorAndLimitsAreUsed() {
		var editor = new FormMarkupEditor { ShowToolStrip = false };
		var view = new FormDesignerView(editor) { NameMaxLength = 40, DescriptionMaxLength = 80 };
		_views.Add(view);

		Assert.That(view.Editor, Is.SameAs(editor));
		Assert.That(editor.Parent, Is.Not.Null);
		Assert.That(editor.ShowToolStrip, Is.False, "Whether the editor shows its own tool strip is the host's choice.");
		Assert.That(view.NameMaxLength, Is.EqualTo(40));
		Assert.That(Find<TextBox>(view, "_nameTextBox").MaxLength, Is.EqualTo(40));
		Assert.That(Find<TextBox>(view, "_descriptionTextBox").MaxLength, Is.EqualTo(80));
		Assert.That(() => new FormDesignerView(null), Throws.ArgumentNullException);
	}

	/// <summary>The text boxes begin where the editor beneath them begins, and each label's text where its box does.</summary>
	[Test]
	public void TheBoxesAndTheirLabelsStandOnOneLine() {
		var view = Create(null);
		var name = Find<TextBox>(view, "_nameTextBox");
		var description = Find<TextBox>(view, "_descriptionTextBox");

		// A label draws its text two pixels inside its left edge, so it stands two pixels left of the box it names
		Assert.That(name.Left, Is.EqualTo(0), "The editor fills the view from its left edge, and so does the first box.");
		Assert.That(description.Right, Is.EqualTo(description.Parent.ClientSize.Width), "The last box ends where the editor ends.");
		Assert.That(Find<Label>(view, "_nameLabel").Left, Is.EqualTo(name.Left - 2));
		Assert.That(Find<Label>(view, "_descriptionLabel").Left, Is.EqualTo(description.Left - 2));
	}

	/// <summary>
	/// A design that the host shows, or that was saved, is no edit. The state event every control has, which a parent follows to learn
	/// that something on it was changed, stays silent for it once the view has loaded, and speaks when something is typed. The view's own
	/// announcement tells of both.
	/// </summary>
	[Test]
	public async Task AShownOrSavedDesignIsNoEditOfTheControl() {
		// A view that has loaded, with an editor that draws nothing, so the browser engine is not asked
		var view = new FormDesignerView(new UndrawnEditor()) { Store = new MemoryStore() };
		_views.Add(view);
		view.CreateControl();
		var edits = 0;
		var announced = 0;
		((UserControlEx)view).StateChanged += () => edits++;
		view.DesignChanged += () => announced++;

		view.ShowDesign(new FormDesign("Toolbox Talk", "Before a shift", ToolboxTalk) { Key = 7 });
		Assert.That((edits, announced), Is.EqualTo((0, 1)));
		Assert.That(view.Updating, Is.False);

		Find<TextBox>(view, "_nameTextBox").Text = "Daily Toolbox Talk";
		Assert.That(edits, Is.GreaterThan(0), "What is typed is an edit of the control.");
		Assert.That(announced, Is.GreaterThan(1));

		(edits, announced) = (0, 0);
		await view.SaveFormAsync();
		Assert.That((edits, announced), Is.EqualTo((0, 1)));
		Assert.That(view.IsEdited, Is.False);
	}

	private FormDesignerView Create(IFormDesignStore store) {
		var view = new FormDesignerView { Store = store };
		_views.Add(view);
		return view;
	}

	private static TControl Find<TControl>(FormDesignerView view, string name)
		where TControl : Control
		=> view.Controls.Find(name, true).OfType<TControl>().Single();

	// An editor whose build step fails, which becomes a problem of the text, so that a loaded view shows no page
	private sealed class UndrawnEditor : FormMarkupEditor {
		protected override Task<MarkupEditorPreview> BuildPreviewAsync(string text, CancellationToken cancellationToken)
			=> throw new InvalidOperationException("This test draws nothing.");
	}

	// Keeps designs in memory, numbers the ones it stores first and trims their names, and refuses or forgets when told to
	private sealed class MemoryStore : IFormDesignStore {
		public List<FormDesign> Saved { get; } = [];

		public string[] Refusal { get; set; }

		public FormDesign Stored { get; set; }

		public bool Gone { get; set; }

		public Task<Result<FormDesign>> SaveAsync(FormDesign design, CancellationToken cancellationToken) {
			if (Refusal != null)
				return Task.FromResult(Result<FormDesign>.Error(Refusal));
			Stored = design with { Key = design.Key ?? Saved.Count + 1, Name = design.Name.Trim() };
			Saved.Add(Stored);
			return Task.FromResult(Result<FormDesign>.From(Stored));
		}

		public Task<FormDesign> FetchAsync(FormDesign design, CancellationToken cancellationToken) => Task.FromResult(Gone ? null : Stored ?? design);
	}
}
