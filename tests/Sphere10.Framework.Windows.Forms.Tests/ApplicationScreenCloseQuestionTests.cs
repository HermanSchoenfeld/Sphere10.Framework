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
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Application;
using Sphere10.Framework.Application.UI;
using FormsUI = global::Sphere10.Framework.Windows.Forms;
using SharedUI = global::Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>
/// The question a screen asks before its host closes it: Save, Discard or Cancel while it holds unsaved changes. The probes answer in
/// place of the dialog, so no test shows a window.
/// </summary>
[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class ApplicationScreenCloseQuestionTests {
	private bool _startedFramework;

	[OneTimeSetUp]
	public void StartFramework() {
		_startedFramework = !Sphere10Framework.Instance.IsStarted;
		if (_startedFramework)
			Sphere10Framework.Instance
				.Build()
				.StartFramework();
	}

	[OneTimeTearDown]
	public void StopFramework() {
		if (_startedFramework)
			Sphere10Framework.Instance.EndFramework();
	}

	[Test]
	public async Task AScreenWithoutUnsavedChangesClosesWithoutAQuestion() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new EditProbeScreen();
		host.ShowScreen(screen);

		Assert.That(await host.CloseScreenAsync(screen), Is.True);

		Assert.That(screen.AskCount, Is.Zero);
		Assert.That(screen.SaveCount, Is.Zero);
		Assert.That(screen.IsDisposed, Is.True);
	}

	[Test]
	public async Task SaveStoresTheChangesAndThenTheScreenCloses() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Save };
		host.ShowScreen(screen);

		Assert.That(await host.CloseScreenAsync(screen), Is.True);

		Assert.That(screen.AskCount, Is.EqualTo(1));
		Assert.That(screen.SaveCount, Is.EqualTo(1));
		Assert.That(screen.IsDisposed, Is.True);
		Assert.That(host.Screens, Is.Empty);
	}

	[Test]
	public async Task DiscardClosesTheScreenWithoutSaving() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Discard };
		host.ShowScreen(screen);

		Assert.That(await host.CloseScreenAsync(screen), Is.True);

		Assert.That(screen.AskCount, Is.EqualTo(1));
		Assert.That(screen.SaveCount, Is.Zero);
		Assert.That(screen.IsDisposed, Is.True);
	}

	[Test]
	public async Task CancelKeepsTheScreenOpenWithItsChanges() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		host.ShowScreen(screen);

		Assert.That(await host.CloseScreenAsync(screen), Is.False);

		Assert.That(screen.AskCount, Is.EqualTo(1));
		Assert.That(screen.SaveCount, Is.Zero);
		Assert.That(screen.IsDisposed, Is.False);
		Assert.That(screen.Edited, Is.True);
		Assert.That(host.ActiveScreen, Is.SameAs(screen));
		Assert.That(host.TabControl.TabCount, Is.EqualTo(1));
	}

	[Test]
	public async Task AFailedSaveIsReportedAndKeepsTheScreenOpen() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Save, SaveFailure = new InvalidOperationException("The name is taken.") };
		host.ShowScreen(screen);

		Assert.That(await host.CloseScreenAsync(screen), Is.False);

		Assert.That(screen.SaveCount, Is.EqualTo(1));
		Assert.That(screen.ReportedErrors.Select(error => error.Message), Is.EqualTo(new[] { "The name is taken." }));
		Assert.That(screen.IsDisposed, Is.False);
		Assert.That(screen.Edited, Is.True);
		Assert.That(host.ActiveScreen, Is.SameAs(screen));
	}

	[Test]
	public async Task TheHideGuardDecidesBeforeTheQuestionIsAsked() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Discard, CancelHide = true };
		host.ShowScreen(screen);

		Assert.That(await host.CloseScreenAsync(screen), Is.False);
		Assert.That(screen.AskCount, Is.Zero);

		screen.CancelHide = false;
		Assert.That(await host.CloseScreenAsync(screen), Is.True);
		Assert.That(screen.AskCount, Is.EqualTo(1));
	}

	[Test]
	public async Task CloseAllKeepsEveryScreenWhenOneAnswersCancel() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var first = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Discard };
		var second = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		var third = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Discard };
		host.ShowScreen(first);
		host.ShowScreen(second);
		host.ShowScreen(third);

		Assert.That(await host.CloseAllScreensAsync(), Is.False);

		// A screen asked before the one that cancelled keeps its changes, and none after it is asked
		Assert.That(new[] { first.AskCount, second.AskCount, third.AskCount }, Is.EqualTo(new[] { 1, 1, 0 }));
		Assert.That(host.Screens, Has.Length.EqualTo(3));
		Assert.That(first.IsDisposed || second.IsDisposed || third.IsDisposed, Is.False);
		Assert.That(first.Edited, Is.True);
		Assert.That(host.TabControl.TabCount, Is.EqualTo(3));

		second.Answer = UnsavedChangesAnswer.Save;
		Assert.That(await host.CloseAllScreensAsync(), Is.True);
		Assert.That(second.SaveCount, Is.EqualTo(1));
		Assert.That(host.Screens, Is.Empty);
	}

	[Test]
	public void ASingleViewHostAsksBeforeAnotherScreenReplacesTheScreenItCloses() {
		using var host = new FormsUI.ApplicationScreenHost();
		var edited = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		var other = new EditProbeScreen();
		host.ShowScreen(edited);

		Assert.That(host.ShowScreen(other), Is.False);
		Assert.That(host.ActiveScreen, Is.SameAs(edited));
		Assert.That(edited.IsDisposed, Is.False);
		Assert.That(edited.AskCount, Is.EqualTo(1));

		edited.Answer = UnsavedChangesAnswer.Save;
		Assert.That(host.ShowScreen(other), Is.True);
		Assert.That(edited.SaveCount, Is.EqualTo(1));
		Assert.That(edited.IsDisposed, Is.True);
		Assert.That(host.ActiveScreen, Is.SameAs(other));
		other.Dispose();
	}

	[Test]
	public async Task ASingleViewHostAsksOnItsAsynchronousPathToo() {
		using var host = new FormsUI.ApplicationScreenHost();
		var edited = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		var other = new EditProbeScreen();
		host.ShowScreen(edited);

		Assert.That(await host.ShowScreenAsync(other), Is.False);
		Assert.That(host.ActiveScreen, Is.SameAs(edited));

		edited.Answer = UnsavedChangesAnswer.Discard;
		Assert.That(await host.ShowScreenAsync(other), Is.True);
		Assert.That(edited.IsDisposed, Is.True);
		Assert.That(edited.SaveCount, Is.Zero);
		other.Dispose();
	}

	[Test]
	public void ASingleViewHostDoesNotAskTheScreenItKeeps() {
		using var host = new FormsUI.ApplicationScreenHost();
		var kept = new KeptEditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		var other = new EditProbeScreen();
		host.ShowScreen(kept);

		Assert.That(host.ShowScreen(other), Is.True);

		Assert.That(kept.AskCount, Is.Zero);
		Assert.That(kept.IsDisposed, Is.False);
		Assert.That(host.Screens, Does.Contain(kept));
		Assert.That(host.ShowScreen(kept), Is.True);
		Assert.That(kept.Edited, Is.True);
	}

	[Test]
	public void ASingleViewHostAsksBeforeItHoldsItsDrawingOrBuildsTheScreenThatFollows() {
		using var host = new CountingHost();
		using var block = new ApplicationBlock();
		block.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(EditProbeScreen)));
		var edited = (EditProbeScreen)host.ActivateScreen(block, typeof(EditProbeScreen));
		edited.Edited = true;
		edited.Answer = UnsavedChangesAnswer.Cancel;
		var asked = new List<(bool Updating, int Created)>();
		edited.WhenAsked = () => asked.Add((IsUpdating(host), host.Created));

		// The question is a dialog, which is answered while the window handles other messages, so nothing may hold its drawing meanwhile
		Assert.That(host.ActivateScreen(block, typeof(EditProbeScreen)), Is.Null);
		Assert.That(asked, Is.EqualTo(new[] { (false, 1) }));
		Assert.That(host.Created, Is.EqualTo(1), "A change the user cancels builds no screen.");
		Assert.That(host.ActiveScreen, Is.SameAs(edited));
		Assert.That(IsUpdating(host), Is.False);

		edited.Answer = UnsavedChangesAnswer.Discard;
		var next = host.ActivateScreen(block, typeof(EditProbeScreen));
		Assert.That(asked, Is.EqualTo(new[] { (false, 1), (false, 1) }), "It is asked once for each change, and before the next screen exists.");
		Assert.That(next, Is.Not.Null.And.Not.SameAs(edited));
		Assert.That(edited.IsDisposed, Is.True);
		Assert.That(host.ActiveScreen, Is.SameAs(next));
		Assert.That(host.Created, Is.EqualTo(2));
	}

	[Test]
	public void ASingleViewHostAsksBeforeItHoldsItsDrawingToShowAScreenItKeeps() {
		using var host = new CountingHost();
		using var block = new ApplicationBlock();
		block.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(KeptEditProbeScreen)));
		block.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(EditProbeScreen)));
		var kept = host.ActivateScreen(block, typeof(KeptEditProbeScreen));
		var edited = (EditProbeScreen)host.ActivateScreen(block, typeof(EditProbeScreen));
		edited.Edited = true;
		edited.Answer = UnsavedChangesAnswer.Cancel;
		var asked = new List<bool>();
		edited.WhenAsked = () => asked.Add(IsUpdating(host));

		Assert.That(host.ActivateScreen(block, typeof(KeptEditProbeScreen)), Is.Null);
		Assert.That(asked, Is.EqualTo(new[] { false }));
		Assert.That(host.ActiveScreen, Is.SameAs(edited));

		edited.Answer = UnsavedChangesAnswer.Save;
		Assert.That(host.ActivateScreen(block, typeof(KeptEditProbeScreen)), Is.SameAs(kept));
		Assert.That(asked, Is.EqualTo(new[] { false, false }));
		Assert.That(edited.SaveCount, Is.EqualTo(1));
		Assert.That(edited.IsDisposed, Is.True);
		Assert.That(host.Created, Is.EqualTo(2), "The kept screen is shown again, not built again.");
	}

	[Test]
	public void ARequestThatIsCancelledAsksNobodyAndActsOnNoAnswer() {
		using var host = new CountingHost();
		using var block = new ApplicationBlock();
		var definition = new SharedUI.ApplicationScreenDefinition(typeof(EditProbeScreen));
		block.AddScreenDefinition(definition);
		var edited = (EditProbeScreen)host.ActivateScreen(block, typeof(EditProbeScreen));
		edited.Edited = true;
		edited.Answer = UnsavedChangesAnswer.Discard;
		SharedUI.IApplicationScreenHost screens = host;

		// A request that was cancelled before it started asks no screen to leave. The host refuses it before the activation begins, so
		// this half states what a caller sees and passes without the activation's own checks, which the next half is for
		using var cancelled = new CancellationTokenSource();
		cancelled.Cancel();
		Assert.That(() => screens.OpenScreenAsync(block, definition, cancelled.Token), Throws.InstanceOf<OperationCanceledException>());
		Assert.That((edited.HideCount, edited.AskCount), Is.EqualTo((0, 0)));

		// One that is cancelled while the question is open does not act on the answer: no screen is built, and the asked one stays
		using var superseded = new CancellationTokenSource();
		edited.WhenAsked = superseded.Cancel;
		Assert.That(() => screens.OpenScreenAsync(block, definition, superseded.Token), Throws.InstanceOf<OperationCanceledException>());
		Assert.That(edited.AskCount, Is.EqualTo(1));
		Assert.That(host.Created, Is.EqualTo(1), "The answer of a cancelled request builds no screen.");
		Assert.That(host.ActiveScreen, Is.SameAs(edited));
		Assert.That((edited.IsDisposed, edited.Edited), Is.EqualTo((false, true)));
		Assert.That(IsUpdating(host), Is.False);
	}

	[Test]
	public void AScreenThatBecameActiveWhileTheNextOneWasBuiltIsAskedBeforeItIsLeft() {
		// Building the next screen shows another one, as a product's constructor that re-enters the host would
		using var host = new InterruptedHost();
		using var block = new ApplicationBlock();
		block.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(KeptEditProbeScreen)));
		block.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(EditProbeScreen)));
		var kept = (KeptEditProbeScreen)host.ActivateScreen(block, typeof(KeptEditProbeScreen));
		var interloper = new EditProbeScreen { CancelHide = true };
		host.ShowWhileBuilding = interloper;

		// The kept screen agreed to be hidden. The screen that took its place did not, and it is the one the activation would close
		Assert.That(host.ActivateScreen(block, typeof(EditProbeScreen)), Is.Null);
		Assert.That(kept.HideCount, Is.EqualTo(2), "The kept screen was asked by the activation and by the screen shown meanwhile.");
		Assert.That(interloper.HideCount, Is.EqualTo(1), "The screen that is active now is asked, not taken as having agreed.");
		Assert.That(interloper.IsDisposed, Is.False);
		Assert.That(host.ActiveScreen, Is.SameAs(interloper));
		Assert.That(host.Built.IsDisposed, Is.True, "The screen that was built for nothing is disposed.");

		// Once it agrees it is left as any other screen is
		interloper.CancelHide = false;
		host.ShowWhileBuilding = null;
		var next = host.ActivateScreen(block, typeof(EditProbeScreen));
		Assert.That(next, Is.Not.Null);
		Assert.That(interloper.HideCount, Is.EqualTo(2));
		Assert.That(interloper.IsDisposed, Is.True);
		Assert.That(host.ActiveScreen, Is.SameAs(next));
	}

	[Test]
	public void AHideGuardRefusesBeforeTheScreenThatFollowsIsBuilt() {
		using var host = new CountingHost();
		using var block = new ApplicationBlock();
		block.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(EditProbeScreen)));
		var guarded = (EditProbeScreen)host.ActivateScreen(block, typeof(EditProbeScreen));
		guarded.CancelHide = true;

		Assert.That(host.ActivateScreen(block, typeof(EditProbeScreen)), Is.Null);
		Assert.That(host.Created, Is.EqualTo(1));
		Assert.That(guarded.HideCount, Is.EqualTo(1), "The guard is asked once.");

		guarded.CancelHide = false;
		Assert.That(host.ActivateScreen(block, typeof(EditProbeScreen)), Is.Not.Null);
		Assert.That(guarded.HideCount, Is.EqualTo(2));
		Assert.That(guarded.IsDisposed, Is.True);
	}

	[Test]
	public void AWindowAsksBeforeItHoldsItsDrawingToUnregisterABlock() {
		using var form = new FormsUI.BlockMainForm { ScreenMode = ScreenMode.MultiView };
		var block = new FormsUI.ApplicationBlockBuilder()
			.WithName("Test")
			.AddScreen<EditProbeScreen>(screen => screen
				.WithTitle("Open")
			)
			.WithDefaultScreen<EditProbeScreen>()
			.Build();
		form.RegisterBlock(block);
		var edited = (EditProbeScreen)form.ActiveScreen;
		edited.Edited = true;
		edited.Answer = UnsavedChangesAnswer.Cancel;
		var asked = new List<bool>();
		edited.WhenAsked = () => asked.Add(IsUpdating(form.ScreenHost));

		form.UnregisterBlock(block);
		Assert.That(asked, Is.EqualTo(new[] { false }));
		Assert.That(form.IsBlockRegistered(block), Is.True);
		Assert.That(edited.IsDisposed, Is.False);

		edited.Answer = UnsavedChangesAnswer.Discard;
		form.UnregisterBlock(block);
		Assert.That(asked, Is.EqualTo(new[] { false, false }), "It is asked once for each attempt.");
		Assert.That(form.RegisteredBlocks, Is.Empty);
		Assert.That(edited.IsDisposed, Is.True);
	}

	[Test]
	public void ChangingTabsDoesNotAsk() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var edited = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		var other = new EditProbeScreen();
		host.ShowScreen(other);
		host.ShowScreen(edited);

		Assert.That(host.ShowScreen(other), Is.True);

		Assert.That(edited.AskCount, Is.Zero);
		Assert.That(host.ActiveScreen, Is.SameAs(other));
		Assert.That(edited.IsDisposed, Is.False);
	}

	[Test]
	public void ChangingToSingleViewAsksTheScreensItCloses() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var edited = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		var active = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		host.ShowScreen(edited);
		host.ShowScreen(active);

		Assert.That(host.TrySetScreenMode(ScreenMode.SingleView), Is.False);
		Assert.That(host.ScreenMode, Is.EqualTo(ScreenMode.MultiView));
		Assert.That(edited.IsDisposed, Is.False);
		Assert.That(host.TabControl.TabCount, Is.EqualTo(2));

		// The screen that stays on screen is not closed, so it is not asked
		edited.Answer = UnsavedChangesAnswer.Discard;
		Assert.That(host.TrySetScreenMode(ScreenMode.SingleView), Is.True);
		Assert.That(edited.IsDisposed, Is.True);
		Assert.That(active.AskCount, Is.Zero);
		Assert.That(host.ActiveScreen, Is.SameAs(active));
	}

	[Test]
	public void UnregisteringABlockAsksTheScreensItCloses() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		using var block = new ApplicationBlock();
		block.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(EditProbeScreen)));
		var screen = (EditProbeScreen)host.ActivateScreen(block, typeof(EditProbeScreen));
		screen.Edited = true;
		screen.Answer = UnsavedChangesAnswer.Cancel;

		Assert.That(host.UnregisterScreenTypes(block), Is.False);
		Assert.That(screen.IsDisposed, Is.False);
		Assert.That(host.Screens, Does.Contain(screen));

		screen.Answer = UnsavedChangesAnswer.Discard;
		Assert.That(host.UnregisterScreenTypes(block), Is.True);
		Assert.That(screen.IsDisposed, Is.True);
	}

	[Test]
	public async Task TheExitGuardAsksEveryScreenAndClosesNone() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var first = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Discard };
		var second = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		host.ShowScreen(first);
		host.ShowScreen(second);

		Assert.That(await host.CanNavigateAsync(), Is.False);
		Assert.That(new[] { first.AskCount, second.AskCount }, Is.EqualTo(new[] { 1, 1 }));

		// The guard permits the exit; the application closes the screens afterwards
		second.Answer = UnsavedChangesAnswer.Save;
		Assert.That(await host.CanNavigateAsync(), Is.True);
		Assert.That(second.SaveCount, Is.EqualTo(1));
		Assert.That(first.IsDisposed || second.IsDisposed, Is.False);
		Assert.That(host.Screens, Has.Length.EqualTo(2));
	}

	[Test]
	public async Task TheCloseGuardOfOneScreenAsksIt() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		host.ShowScreen(screen);

		Assert.That(await host.CanCloseScreenAsync(screen), Is.False);
		screen.Answer = UnsavedChangesAnswer.Discard;
		Assert.That(await host.CanCloseScreenAsync(screen), Is.True);
		Assert.That(screen.IsDisposed, Is.False);
	}

	[Test]
	public async Task AnAnswerThatComesLaterIsAwaitedAndTheScreenStaysUntilThen() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new PendingProbeScreen();
		var other = new EditProbeScreen();
		host.ShowScreen(other);
		host.ShowScreen(screen);

		var close = host.CloseScreenAsync(screen);
		Assert.That(close.IsCompleted, Is.False);
		Assert.That(screen.IsDisposed, Is.False);
		Assert.That(host.TabControl.TabCount, Is.EqualTo(2));

		// While the question is open the screen is neither asked again nor left
		Assert.That(await host.CanCloseScreenAsync(screen), Is.False);
		Assert.That(await host.CanNavigateAsync(), Is.False);
		Assert.That(host.ShowScreen(other), Is.False);
		Assert.That(screen.AskCount, Is.EqualTo(1));
		Assert.That(host.ActiveScreen, Is.SameAs(screen));

		screen.PendingAnswer.SetResult(true);
		Assert.That(await close, Is.True);
		Assert.That(screen.IsDisposed, Is.True);
		Assert.That(host.ActiveScreen, Is.SameAs(other));
	}

	[Test]
	public async Task AScreenThatLeftTheHostWhileItsQuestionWasOpenEndsTheClose() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		using var block = new ApplicationBlock();
		block.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(EditProbeScreen)));
		var first = new PendingProbeScreen();
		host.ShowScreen(first);
		var second = host.ActivateScreen(block, typeof(EditProbeScreen));

		// The block's screen goes by another route while the first screen's question is open
		var close = host.CloseScreensAsync(new ApplicationScreen[] { first, second });
		Assert.That(close.IsCompleted, Is.False);
		Assert.That(host.UnregisterScreenTypes(block), Is.True);
		Assert.That(second.IsDisposed, Is.True);
		first.PendingAnswer.SetResult(true);

		Assert.That(await close, Is.False);
		Assert.That(first.IsDisposed, Is.False);
		Assert.That(host.Screens, Is.EqualTo(new[] { first }));
	}

	[Test]
	public void TheSynchronousCloseWaitsForAnAnswerThatComesLater() {
		using var context = UseWindowsFormsContext();
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new DelayedProbeScreen { Allow = true };
		host.ShowScreen(screen);

		Assert.That(host.CloseScreen(screen), Is.True);

		Assert.That(screen.AskCount, Is.EqualTo(1));
		Assert.That(screen.IsDisposed, Is.True);
	}

	[Test]
	public void TheSynchronousReplacementWaitsForAnAnswerThatComesLater() {
		using var context = UseWindowsFormsContext();
		using var host = new FormsUI.ApplicationScreenHost();
		var screen = new DelayedProbeScreen { Allow = false };
		var other = new EditProbeScreen();
		host.ShowScreen(screen);

		Assert.That(host.ShowScreen(other), Is.False);
		Assert.That(host.ActiveScreen, Is.SameAs(screen));

		screen.Allow = true;
		Assert.That(host.ShowScreen(other), Is.True);
		Assert.That(screen.IsDisposed, Is.True);
		Assert.That(host.ActiveScreen, Is.SameAs(other));
		other.Dispose();
	}

	[Test]
	public async Task AScreenThatDecidesForItselfReplacesTheQuestion() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new DelayedProbeScreen { Allow = false };
		host.ShowScreen(screen);

		Assert.That(await host.CloseScreenAsync(screen), Is.False);
		screen.Allow = true;
		Assert.That(await host.CloseScreenAsync(screen), Is.True);
		Assert.That(screen.AskCount, Is.EqualTo(2));
	}

	[Test]
	public async Task ClearingTheSelectionAsksTheScreenItCloses() {
		using var host = new FormsUI.ApplicationScreenHost();
		var edited = new EditProbeScreen { Edited = true, Answer = UnsavedChangesAnswer.Cancel };
		host.ShowScreen(edited);

		Assert.That(await host.ClearSelectionAsync(), Is.False);
		Assert.That(host.ActiveScreen, Is.SameAs(edited));
		Assert.That(edited.IsDisposed, Is.False);

		edited.Answer = UnsavedChangesAnswer.Discard;
		Assert.That(await host.ClearSelectionAsync(), Is.True);
		Assert.That(edited.IsDisposed, Is.True);
	}

	[Test]
	public async Task TheQuestionNamesTheScreenUnlessTheScreenWordsItsOwn() {
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		var screen = new EditProbeScreen { Title = "Price List" };
		host.ShowScreen(screen);

		Assert.That(screen.Question, Does.StartWith("Price List has changes that are not saved."));
		Assert.That(await host.CloseScreenAsync(screen), Is.True);
	}

	// A synchronous test waits on the Windows Forms context, where a later answer continues, as an application's UI thread does. The
	// context is not disposed: that would destroy the window every Windows Forms context of the thread posts to.
	private static IDisposable UseWindowsFormsContext() {
		var previous = SynchronizationContext.Current;
		if (previous is not System.Windows.Forms.WindowsFormsSynchronizationContext)
			SynchronizationContext.SetSynchronizationContext(new System.Windows.Forms.WindowsFormsSynchronizationContext());
		return Tools.Scope.ExecuteOnDispose(() => SynchronizationContext.SetSynchronizationContext(previous));
	}

	// Whether the host is inside an update scope, which holds its drawing and its window's
	private static bool IsUpdating(FormsUI.ApplicationScreenHost host)
		=> (bool)typeof(FormsUI.ApplicationScreenHost).GetField("_updating", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);

	/// <summary>A host that counts the screens it builds.</summary>
	private sealed class CountingHost : FormsUI.ApplicationScreenHost {
		public int Created { get; private set; }

		protected override ApplicationScreen CreateScreen(FormsUI.IApplicationBlock Block, Type ScreenType) {
			Created++;
			return base.CreateScreen(Block, ScreenType);
		}
	}

	/// <summary>A host in which building a screen shows another screen first.</summary>
	private sealed class InterruptedHost : FormsUI.ApplicationScreenHost {
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public ApplicationScreen ShowWhileBuilding { get; set; }
		public ApplicationScreen Built { get; private set; }

		protected override ApplicationScreen CreateScreen(FormsUI.IApplicationBlock Block, Type ScreenType) {
			if (ShowWhileBuilding != null && ScreenType == typeof(EditProbeScreen))
				ShowScreen(ShowWhileBuilding);
			return Built = base.CreateScreen(Block, ScreenType);
		}
	}

	/// <summary>A screen that answers its own unsaved-changes question, and counts what the base asked of it.</summary>
	public class EditProbeScreen : ApplicationScreen {
		public EditProbeScreen() => ActivationMode = ScreenActivationMode.MultiInstance;

		[DefaultValue(false)] public bool Edited { get; set; }
		[DefaultValue(false)] public bool CancelHide { get; set; }
		[DefaultValue(UnsavedChangesAnswer.Save)] public UnsavedChangesAnswer Answer { get; set; }
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Exception SaveFailure { get; set; }
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Action WhenAsked { get; set; }
		public int AskCount { get; private set; }
		public int HideCount { get; private set; }
		public int SaveCount { get; private set; }
		public List<Exception> ReportedErrors { get; } = new();

		public override bool HasUnsavedChanges => Edited;

		public string Question => UnsavedChangesText;

		protected override Task<UnsavedChangesAnswer> AskUnsavedChangesAsync(CancellationToken cancellationToken) {
			AskCount++;
			WhenAsked?.Invoke();
			return Task.FromResult(Answer);
		}

		protected override Task SaveChangesAsync(CancellationToken cancellationToken) {
			SaveCount++;
			if (SaveFailure != null)
				throw SaveFailure;
			Edited = false;
			return Task.CompletedTask;
		}

		protected override Task ReportActionErrorAsync(string action, Exception error) {
			ReportedErrors.Add(error);
			return Task.CompletedTask;
		}

		protected override void OnHide(ref bool cancelHide) {
			base.OnHide(ref cancelHide);
			HideCount++;
			cancelHide |= CancelHide;
		}
	}

	/// <summary>An edited screen a single-view host keeps while another screen shows.</summary>
	public class KeptEditProbeScreen : EditProbeScreen {
		public KeptEditProbeScreen() => ActivationMode = ScreenActivationMode.SingleInstance;
	}

	/// <summary>A screen whose answer the test gives when it chooses to.</summary>
	public class PendingProbeScreen : ApplicationScreen {
		public PendingProbeScreen() => ActivationMode = ScreenActivationMode.MultiInstance;

		public TaskCompletionSource<bool> PendingAnswer { get; } = new();
		public int AskCount { get; private set; }

		protected override Task<bool> ConfirmCloseAsync(CancellationToken cancellationToken) {
			AskCount++;
			return PendingAnswer.Task;
		}
	}

	/// <summary>A screen that answers after its thread has handled other messages.</summary>
	public class DelayedProbeScreen : ApplicationScreen {
		public DelayedProbeScreen() => ActivationMode = ScreenActivationMode.MultiInstance;

		[DefaultValue(false)] public bool Allow { get; set; }
		public int AskCount { get; private set; }

		protected override async Task<bool> ConfirmCloseAsync(CancellationToken cancellationToken) {
			AskCount++;
			await Task.Delay(30, cancellationToken);
			return Allow;
		}
	}
}
