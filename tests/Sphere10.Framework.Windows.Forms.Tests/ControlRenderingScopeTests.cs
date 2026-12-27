// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using Tools;

namespace Sphere10.Framework.Windows.Forms.Tests;

[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class ControlRenderingScopeTests {
	// BM_CLICK, which a button's window procedure answers with a click.
	private const uint ButtonClickMessage = 0x00F5;
	// GWLP_WNDPROC, the index of a window's current window procedure.
	private const int WindowProcedureIndex = -4;

	[TestCase(false, false)]
	[TestCase(true, false)]
	[TestCase(false, true)]
	[TestCase(true, true)]
	public void ReparentedTreeReceivesOneCompletePaintWhenItsOriginalScopeEnds(bool repaintImmediately, bool disposeOriginalRoot) {
		using var original = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000) };
		using var destination = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-18000, -18000) };
		using var moved = new CountingPanel { Dock = DockStyle.Fill, Padding = new Padding(7) };
		using var child = new CountingPanel { Dock = DockStyle.Fill };
		original.Controls.Add(moved);
		moved.Controls.Add(child);
		original.Show();
		destination.Show();
		System.Windows.Forms.Application.DoEvents();
		using (original.EnterRenderingScope(repaintImmediately)) {
			destination.Controls.Add(moved);
			if (disposeOriginalRoot)
				original.Dispose();
			// Observe the final repaint rather than incidental exposure queued by native reparenting.
			WinAPI.USER32.ValidateRect(new HandleRef(moved, moved.Handle), IntPtr.Zero);
			WinAPI.USER32.ValidateRect(new HandleRef(child, child.Handle), IntPtr.Zero);
			moved.ResetCounts();
			child.ResetCounts();
		}
		Assert.That(moved.PaintCount, Is.EqualTo(repaintImmediately ? 1 : 0), "The released subtree follows the requested immediate/deferred paint policy even after leaving its original root.");
		System.Windows.Forms.Application.DoEvents();
		Assert.Multiple(() => {
			Assert.That(moved.PaintCount, Is.EqualTo(1), "The reparented root must receive its completed native paint exactly once.");
			Assert.That(child.PaintCount, Is.EqualTo(1), "The final invalidation must include descendants in the new window.");
			Assert.That(moved.LastUpdateRegion, Is.EqualTo(moved.ClientRectangle));
			Assert.That(child.LastUpdateRegion, Is.EqualTo(child.ClientRectangle));
			Assert.That(WinAPI.USER32.IsWindowVisible(moved.Handle), Is.True);
			Assert.That(WinAPI.USER32.IsWindowVisible(child.Handle), Is.True);
		});
	}

	[Test]
	public void ReparentedTreeRemainsSuppressedUntilItsNewOwnersScopeEnds() {
		using var original = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000) };
		using var destination = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-18000, -18000) };
		using var moved = new CountingPanel { Dock = DockStyle.Fill, Padding = new Padding(7) };
		using var child = new CountingPanel { Dock = DockStyle.Fill };
		original.Controls.Add(moved);
		moved.Controls.Add(child);
		original.Show();
		destination.Show();
		System.Windows.Forms.Application.DoEvents();
		using var oldOwner = original.EnterRenderingScope();
		using (destination.EnterRenderingScope()) {
			destination.Controls.Add(moved);
			moved.ResetCounts();
			child.ResetCounts();
			oldOwner.Dispose();
			System.Windows.Forms.Application.DoEvents();
			Assert.That(moved.EnableRedrawCount, Is.Zero, "The new owner still holds redraw suppression.");
			Assert.That(moved.PaintCount, Is.Zero);
			Assert.That(child.PaintCount, Is.Zero);
		}
		System.Windows.Forms.Application.DoEvents();
		Assert.Multiple(() => {
			Assert.That(moved.EnableRedrawCount, Is.EqualTo(1));
			Assert.That(child.EnableRedrawCount, Is.EqualTo(1));
			Assert.That(moved.PaintCount, Is.EqualTo(1));
			Assert.That(child.PaintCount, Is.EqualTo(1));
		});
	}

	[Test]
	public void DeferredPaintingCompletesLayoutAndVisibilityBeforeTheNextNativePaintCycle() {
		using var form = new Form();
		using var parent = new CountingPanel { Dock = DockStyle.Fill };
		using var child = new Button { Dock = DockStyle.Fill };
		using var hidden = new TextBox();
		form.Controls.Add(parent);
		parent.Controls.Add(child);
		parent.Controls.Add(hidden);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		parent.ResetCounts();
		using (parent.EnterRenderingScope(repaintImmediately: false)) {
			parent.Padding = new Padding(13);
			hidden.Hide();
		}
		Assert.Multiple(() => {
			Assert.That(parent.EnableRedrawCount, Is.EqualTo(1));
			Assert.That(parent.LayoutCount, Is.EqualTo(1));
			Assert.That(child.Bounds, Is.EqualTo(new Rectangle(13, 13, parent.ClientSize.Width - 26, parent.ClientSize.Height - 26)));
			Assert.That(hidden.Visible, Is.False);
			Assert.That(WinAPI.USER32.IsWindowVisible(hidden.Handle), Is.False);
			Assert.That(parent.PaintCount, Is.Zero, "Restoring drawing does not force a paint inside the operation that released the scope.");
		});
		System.Windows.Forms.Application.DoEvents();
		TestContext.WriteLine($"Deferred paint callbacks: native={parent.NativePaintCount}, print-client={parent.PrintClientCount}, OnPaint={parent.PaintCount}, update={parent.LastUpdateRegion}, client={parent.ClientRectangle}.");

		// Themed buttons also ask their parent to paint into the child's DC; count the parent's own native paint cycle.
		Assert.Multiple(() => {
			Assert.That(parent.NativePaintCount, Is.EqualTo(1), "The normal native paint cycle renders the final state once.");
			Assert.That(parent.LastUpdateRegion, Is.EqualTo(parent.ClientRectangle), "The deferred native paint must cover the parent's complete final layout.");
		});
	}

	[Test]
	public void NestedScopesSuppressRealWindowPaintingAndFlushChildLayoutOnce() {
		using var form = new Form();
		using var parent = new CountingPanel { Dock = DockStyle.Fill, Padding = new Padding(3) };
		using var child = new CountingPanel { Dock = DockStyle.Fill };
		using var fill = new Button { Dock = DockStyle.Fill };
		form.Controls.Add(parent);
		parent.Controls.Add(child);
		child.Controls.Add(fill);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		parent.ResetCounts();
		child.ResetCounts();
		using (parent.EnterRenderingScope()) {
			using (parent.EnterRenderingScope()) {
				using (child.EnterRenderingScope()) {
					child.Padding = new Padding(11);
					parent.Invalidate(true);
					System.Windows.Forms.Application.DoEvents();
					Assert.That(parent.PaintCount, Is.Zero);
					Assert.That(child.LayoutCount, Is.Zero);
					Assert.That(parent.DisableRedrawCount, Is.EqualTo(1));
					Assert.That(child.DisableRedrawCount, Is.EqualTo(1));
				}
			}
			Assert.That(parent.EnableRedrawCount, Is.Zero);
			Assert.That(child.LayoutCount, Is.Zero);
		}
		Assert.That(parent.EnableRedrawCount, Is.EqualTo(1));
		Assert.That(child.EnableRedrawCount, Is.EqualTo(1));
		Assert.That(child.LayoutCount, Is.EqualTo(1));
		Assert.That(fill.Bounds, Is.EqualTo(new Rectangle(11, 11, child.ClientSize.Width - 22, child.ClientSize.Height - 22)));
		Assert.That(parent.PaintCount, Is.EqualTo(1), "The outer scope performs one final native paint.");
	}

	[Test]
	public void FailedEntryRestoresPreviouslySuppressedControlsAndCanBeRetried() {
		using var form = new Form();
		using var parent = new CountingPanel { Dock = DockStyle.Fill, Padding = new Padding(3) };
		using var child = new FailingLayoutPanel { Dock = DockStyle.Fill };
		form.Controls.Add(parent);
		parent.Controls.Add(child);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		parent.ResetCounts();
		child.ResetCounts();
		child.FailOnNextEnumeration();
		var failure = Assert.Throws<InvalidOperationException>(() => parent.EnterRenderingScope());
		Assert.That(failure, Is.SameAs(child.Failure));
		Assert.That(parent.DisableRedrawCount, Is.EqualTo(1));
		Assert.That(parent.EnableRedrawCount, Is.EqualTo(1));
		Assert.That(child.DisableRedrawCount, Is.EqualTo(1));
		Assert.That(child.EnableRedrawCount, Is.EqualTo(1));
		using (parent.EnterRenderingScope())
			child.Padding = new Padding(7);
		Assert.That(parent.DisableRedrawCount, Is.EqualTo(2));
		Assert.That(parent.EnableRedrawCount, Is.EqualTo(2));
		Assert.That(child.DisableRedrawCount, Is.EqualTo(2));
		Assert.That(child.EnableRedrawCount, Is.EqualTo(2));
		Assert.That(child.LayoutCount, Is.EqualTo(1), "The failed acquisition must not leave the child layout suspended.");
	}

	[Test]
	public void FailedLayoutResumptionRestoresEveryWindowAndPreservesTheOriginalFailure() {
		using var form = new Form();
		using var parent = new CountingPanel { Dock = DockStyle.Fill, Padding = new Padding(3) };
		using var failing = new FailingLayoutPanel { Dock = DockStyle.Top };
		using var sibling = new CountingPanel { Dock = DockStyle.Fill };
		form.Controls.Add(parent);
		parent.Controls.Add(failing);
		parent.Controls.Add(sibling);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		parent.ResetCounts();
		failing.ResetCounts();
		sibling.ResetCounts();
		var rendering = parent.EnterRenderingScope();
		failing.Padding = new Padding(5);
		sibling.Padding = new Padding(7);
		failing.FailOnNextLayout();
		var failure = Assert.Throws<InvalidOperationException>(rendering.Dispose);
		Assert.That(failure, Is.SameAs(failing.Failure));
		Assert.That(parent.EnableRedrawCount, Is.EqualTo(1));
		Assert.That(failing.EnableRedrawCount, Is.EqualTo(1));
		Assert.That(sibling.EnableRedrawCount, Is.EqualTo(1));
		Assert.That(sibling.LayoutCount, Is.EqualTo(1));
		using (parent.EnterRenderingScope())
			failing.Padding = new Padding(9);
		Assert.That(failing.LayoutCount, Is.EqualTo(1), "The recovery pass must balance the failed native layout resumption.");
		Assert.That(parent.EnableRedrawCount, Is.EqualTo(2));
	}

	[Test]
	public void ScopeRestoresDrawingAfterAnExceptionAndCanBeReentered() {
		using var panel = new CountingPanel();
		panel.CreateControl();
		panel.ResetCounts();
		Assert.That(() => {
			using var rendering = panel.EnterRenderingScope();
			panel.Padding = new Padding(4);
			throw new InvalidOperationException("Aborted update");
		}, Throws.InvalidOperationException);
		Assert.That(panel.DisableRedrawCount, Is.EqualTo(1));
		Assert.That(panel.EnableRedrawCount, Is.EqualTo(1));
		using (panel.EnterRenderingScope())
			panel.Padding = new Padding(6);
		Assert.That(panel.DisableRedrawCount, Is.EqualTo(2));
		Assert.That(panel.EnableRedrawCount, Is.EqualTo(2));
	}

	[Test]
	public void ScopeDoesNotForceHandlesAndSuppressesHandlesCreatedDuringTheUpdate() {
		using var panel = new CountingPanel();
		using (panel.EnterRenderingScope()) {
			Assert.That(panel.IsHandleCreated, Is.False);
			panel.CreateControl();
			Assert.That(panel.DisableRedrawCount, Is.EqualTo(1));
			Assert.That(panel.EnableRedrawCount, Is.Zero);
		}
		Assert.That(panel.EnableRedrawCount, Is.EqualTo(1));
	}

	[Test]
	public void AddedAndNewlyVisibleChildrenJoinTheSuppressionScope() {
		using var form = new Form();
		using var parent = new CountingPanel { Dock = DockStyle.Fill };
		using var hidden = new CountingPanel { Visible = false };
		form.Controls.Add(parent);
		parent.Controls.Add(hidden);
		form.Show();
		_ = hidden.Handle;
		hidden.ResetCounts();
		using var added = new CountingPanel();
		using (parent.EnterRenderingScope()) {
			parent.Controls.Add(added);
			hidden.Visible = true;
			Assert.That(added.DisableRedrawCount, Is.EqualTo(1));
			Assert.That(hidden.DisableRedrawCount, Is.EqualTo(1));
			Assert.That(added.EnableRedrawCount, Is.Zero);
		}
		Assert.That(added.EnableRedrawCount, Is.EqualTo(1));
		Assert.That(hidden.EnableRedrawCount, Is.EqualTo(1));
		Assert.That(hidden.Visible, Is.True);
	}

	[Test]
	public void HiddenAndDisposedControlsAreNotResurrectedDuringRestoration() {
		using var form = new Form();
		using var parent = new CountingPanel { Dock = DockStyle.Fill };
		using var hidden = new CountingPanel();
		using var removed = new CountingPanel();
		form.Controls.Add(parent);
		parent.Controls.Add(hidden);
		parent.Controls.Add(removed);
		form.Show();
		using (parent.EnterRenderingScope()) {
			hidden.Visible = false;
			removed.Dispose();
		}
		Assert.That(hidden.Visible, Is.False);
		Assert.That(removed.IsDisposed, Is.True);
		Assert.That(parent.EnableRedrawCount, Is.EqualTo(1));
	}

	[Test]
	public void AsynchronousDisposalCompletesOnTheUiThread() => RunWithMessageLoop(async owner => {
		using var panel = new CountingPanel();
		owner.Controls.Add(panel);
		panel.CreateControl();
		panel.ResetCounts();
		var scope = Tools.Scope.EnterRenderingScope(panel);
		var disposal = scope.DisposeAsync();
		Assert.That(disposal.IsCompleted, Is.False);
		Assert.That(panel.EnableRedrawCount, Is.Zero);
		await disposal;
		Assert.That(panel.EnableRedrawCount, Is.EqualTo(1));
	});

	[TestCase(false)]
	[TestCase(true)]
	public void RepeatedCleanupDoesNotFinalizeAgainAfterTheControlIsDisposed(bool asynchronous) => RunWithMessageLoop(async owner => {
		using var panel = new CountingPanel();
		owner.Controls.Add(panel);
		panel.CreateControl();
		using var scope = new CountingRenderingScope(panel);
		if (asynchronous)
			await scope.DisposeAsync();
		else
			scope.Dispose();
		panel.Dispose();
		await scope.DisposeAsync();
		scope.Dispose();
		Assert.That(scope.Finalizations, Is.EqualTo(1), "The native registration and its protected cleanup hook belong to one class owner.");
	});

	[Test]
	public void AsyncCleanupPreservesProtectedOverrideDispatchAndReturnsItsFailure() => RunWithMessageLoop(async owner => {
		using var panel = new CountingPanel();
		owner.Controls.Add(panel);
		panel.CreateControl();
		panel.ResetCounts();
		var scope = new FailingRenderingScope(panel);
		ValueTask disposal = default;
		Assert.That(() => { disposal = scope.DisposeAsync(); }, Throws.Nothing);
		await Assert.ThatAsync(async () => await disposal, Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo("Owned rendering override failure."));
		Assert.That(panel.EnableRedrawCount, Is.EqualTo(1), "The overridable native cleanup must finish on the UI thread before its returned operation reports failure.");
	});

	[TestCase(false, false)]
	[TestCase(true, false)]
	[TestCase(false, true)]
	[TestCase(true, true)]
	public void RetainedParentRestoresItsChildsOwnNativeVisibility(bool hideChild, bool declaredDefault) {
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000) };
		using var parent = new Panel { Dock = DockStyle.Fill };
		using Control child = declaredDefault ? new DefaultHiddenComboBox() : new ComboBox();
		child.Bounds = new Rectangle(10, 10, 180, 24);
		form.Controls.Add(parent);
		parent.Controls.Add(child);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		Assert.That(Sphere10.Framework.Windows.WinAPI.USER32.IsWindowVisible(child.Handle), Is.True);
		using (parent.EnterRenderingScope()) {
			parent.Hide();
			if (hideChild)
				child.Hide();
		}
		parent.Show();
		System.Windows.Forms.Application.DoEvents();
		Assert.That(child.Visible, Is.EqualTo(!hideChild));
		Assert.That(Sphere10.Framework.Windows.WinAPI.USER32.IsWindowVisible(child.Handle), Is.EqualTo(!hideChild), "Showing a retained parent must restore requested native visibility without resurrecting explicitly hidden children.");
	}

	/// <summary>A paint scope answers paint requests without painting, keeps the window visible with its redraw on and repaints only the area asked for.</summary>
	[Test]
	public void PaintScopeKeepsTheWindowVisibleAndRepaintsOnlyTheRequestedArea() {
		// A shown panel with nothing left to paint
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000), Size = new Size(300, 200) };
		using var parent = new CountingPanel { Dock = DockStyle.Fill };
		form.Controls.Add(parent);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		parent.ResetCounts();

		// A request to paint inside the scope is held while the message loop runs
		var requested = new Rectangle(10, 10, 40, 30);
		using (parent.EnterRenderingScope(RenderingSuppression.Paint)) {
			parent.Invalidate(requested);
			System.Windows.Forms.Application.DoEvents();
			Assert.That(parent.PaintCount, Is.Zero, "The held request must not paint.");
			Assert.That(parent.DisableRedrawCount, Is.Zero, "A paint scope leaves native redraw on.");
			Assert.That(WinAPI.USER32.IsWindowVisible(parent.Handle), Is.True, "A paint scope keeps the window visible, so it still takes input.");
		}

		// The end paints the requested area once, at once
		Assert.Multiple(() => {
			Assert.That(parent.PaintCount, Is.EqualTo(1));
			Assert.That(parent.LastUpdateRegion, Is.EqualTo(requested), "Only the held area is painted again.");
			Assert.That(parent.EnableRedrawCount, Is.Zero);
		});
	}

	/// <summary>A paint scope over an update that asked for no paint ends without painting anything.</summary>
	[Test]
	public void PaintScopeThatHeldNothingPaintsNothing() {
		// A shown panel with nothing left to paint
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000) };
		using var parent = new CountingPanel { Dock = DockStyle.Fill };
		using var child = new CountingPanel { Dock = DockStyle.Fill };
		form.Controls.Add(parent);
		parent.Controls.Add(child);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		parent.ResetCounts();
		child.ResetCounts();

		// A scope with no change, then the message loop
		using (parent.EnterRenderingScope(RenderingSuppression.Paint))
			System.Windows.Forms.Application.DoEvents();
		System.Windows.Forms.Application.DoEvents();
		Assert.That(parent.PaintCount + child.PaintCount, Is.Zero);
	}

	/// <summary>A scope that repaints immediately paints, before its dispose returns, a window invalidated inside it whose paint request never
	/// arrived, and leaves the windows that did not change alone.</summary>
	[Test]
	public void ImmediateScopePaintsAnAreaInvalidatedWithoutAPaintRequestBeforeItEnds() {
		// A shown panel and child with nothing left to paint
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000) };
		using var parent = new CountingPanel { Dock = DockStyle.Fill };
		using var child = new CountingPanel { Dock = DockStyle.Fill };
		form.Controls.Add(parent);
		parent.Controls.Add(child);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		parent.ResetCounts();
		child.ResetCounts();

		// The child invalidated inside a scope that never reaches the message loop
		using (parent.EnterRenderingScope(RenderingSuppression.Paint))
			child.Invalidate();
		Assert.That(child.PaintCount, Is.EqualTo(1));
		Assert.That(parent.PaintCount, Is.Zero);
	}

	/// <summary>A control held before its window exists neither erases nor draws its border when the window is created and shown inside a held
	/// parent, and the scope's end paints both. A grid's row detail host is held this way, because adding a control to a parent creates and shows its
	/// window before the parent's scope reaches it.</summary>
	[Test]
	public void AWindowHeldBeforeItExistsNeitherErasesNorDrawsItsBorderUntilTheScopeEnds() {
		// A shown panel with nothing left to paint, and a bordered child without a window
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000), ClientSize = new Size(300, 200) };
		using var parent = new CountingPanel { Dock = DockStyle.Fill };
		using var child = new CountingPanel { BorderStyle = BorderStyle.FixedSingle, Bounds = new Rectangle(10, 10, 120, 60) };
		form.Controls.Add(parent);
		form.Show();
		System.Windows.Forms.Application.DoEvents();

		// The child's window is created and shown inside both scopes, and the message loop runs
		using (parent.EnterRenderingScope(RenderingSuppression.Paint))
		using (child.EnterRenderingScope(RenderingSuppression.Paint)) {
			parent.Controls.Add(child);
			for (var pump = 0; pump < 5; pump++)
				System.Windows.Forms.Application.DoEvents();
			Assert.That(child.IsHandleCreated, Is.True);
			Assert.Multiple(() => {
				Assert.That(child.EraseCount, Is.Zero, "The new window must not erase itself over the held picture.");
				Assert.That(child.FramePaintCount, Is.Zero, "The new window must not draw its border over the held picture.");
				Assert.That(child.NativePaintCount, Is.Zero);
			});
		}

		// The end of the scopes paints the child, border included
		Assert.Multiple(() => {
			Assert.That(child.NativePaintCount, Is.EqualTo(1));
			Assert.That(child.FramePaintCount, Is.GreaterThan(0));
		});
	}

	/// <summary>A paint scope may span an await: the window stays visible while the message loop runs, and the held paint follows the scope's end.</summary>
	[Test]
	public void PaintScopeSpansAnAwait() => RunWithMessageLoop(async owner => {
		// A shown panel with nothing left to paint
		using var panel = new CountingPanel { Dock = DockStyle.Fill };
		owner.Controls.Add(panel);
		await Task.Delay(50);
		panel.ResetCounts();

		// The request is held across the await, during which the loop dispatches the window's paint message
		using (panel.EnterRenderingScope(RenderingSuppression.Paint, repaintImmediately: false)) {
			panel.Invalidate();
			await Task.Delay(100);
			Assert.That(panel.PaintCount, Is.Zero);
			Assert.That(WinAPI.USER32.IsWindowVisible(panel.Handle), Is.True);
		}

		// The next paint cycle paints the panel once
		await Task.Delay(100);
		Assert.That(panel.PaintCount, Is.EqualTo(1));
		Assert.That(panel.LastUpdateRegion, Is.EqualTo(panel.ClientRectangle));
	});

	/// <summary>A tool tip registers its control with the native tool tip window, which subclasses the control's window. A control registered
	/// while its paint is held must keep its own window procedure when the scope ends, so it still paints and takes a click. SystemExpert's
	/// SMTP Mailer showed a blank, dead Send button whenever its tool tip was first set inside a screen transition.</summary>
	[Test]
	public void AControlGivenAToolTipWhileItsPaintIsHeldStillPaintsAndTakesAClickAfterTheScope() {
		// A shown button with nothing left to paint
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000), Size = new Size(300, 200) };
		using var button = new CountingButton { Bounds = new Rectangle(10, 10, 120, 30), Text = "Send" };
		using var tips = new ToolTip();
		form.Controls.Add(button);
		form.Show();
		System.Windows.Forms.Application.DoEvents();

		// The tool tip registers the button inside the scope
		using (form.EnterRenderingScope(RenderingSuppression.Paint))
			tips.SetToolTip(button, "Send this email.");
		System.Windows.Forms.Application.DoEvents();
		button.ResetCounts();

		// The button answers a paint request and a native click, which paints it again
		button.Invalidate();
		button.Update();
		var painted = button.NativePaintCount;
		WinAPI.USER32.SendMessage(new HandleRef(button, button.Handle), ButtonClickMessage, IntPtr.Zero, IntPtr.Zero);
		Assert.Multiple(() => {
			Assert.That(painted, Is.EqualTo(1), "The button's own window procedure must still paint it.");
			Assert.That(button.ClickCount, Is.EqualTo(1), "The button's own window procedure must still take a click.");
		});
	}

	/// <summary>A control whose tool tip was registered before its paint is held keeps the tool tip's native subclass after the scope, so
	/// the tool tip still sees the mouse over the control.</summary>
	[Test]
	public void AHeldControlKeepsTheWindowProcedureItsToolTipInstalled() {
		// A shown button registered with a tool tip, which installs the native subclass as the window procedure
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000), Size = new Size(300, 200) };
		using var button = new CountingButton { Bounds = new Rectangle(10, 10, 120, 30), Text = "Send" };
		using var tips = new ToolTip();
		form.Controls.Add(button);
		form.Show();
		var unregistered = WinAPI.USER32.GetWindowLong(button.Handle, WindowProcedureIndex);
		tips.SetToolTip(button, "Send this email.");
		System.Windows.Forms.Application.DoEvents();
		var registered = WinAPI.USER32.GetWindowLong(button.Handle, WindowProcedureIndex);
		Assert.That(registered, Is.Not.EqualTo(unregistered), "The fixture needs a tool tip that subclasses its control.");
		button.ResetCounts();

		// A paint held and released while the message loop runs
		using (form.EnterRenderingScope(RenderingSuppression.Paint)) {
			button.Invalidate();
			System.Windows.Forms.Application.DoEvents();
			Assert.That(button.NativePaintCount, Is.Zero, "The held request must not reach the button.");
		}
		System.Windows.Forms.Application.DoEvents();
		Assert.Multiple(() => {
			Assert.That(WinAPI.USER32.GetWindowLong(button.Handle, WindowProcedureIndex), Is.EqualTo(registered), "The scope must not take the tool tip's subclass off the button.");
			Assert.That(button.NativePaintCount, Is.EqualTo(1), "The held area is painted once the scope ends.");
		});
	}

	/// <summary>A window replaced while its paint is held takes its hold with it when it is destroyed. The control's new window is held in
	/// its place and painted when the scope ends.</summary>
	[Test]
	public void AWindowRecreatedWhileItsPaintIsHeldIsPaintedWhenTheScopeEnds() {
		// A shown panel and child with nothing left to paint
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000), ClientSize = new Size(300, 200) };
		using var parent = new CountingPanel { Dock = DockStyle.Fill };
		using var child = new CountingPanel { Bounds = new Rectangle(10, 10, 120, 60) };
		form.Controls.Add(parent);
		parent.Controls.Add(child);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		var original = child.Handle;
		child.ResetCounts();

		// The child's window is replaced inside the scope, and the message loop runs
		using (parent.EnterRenderingScope(RenderingSuppression.Paint)) {
			child.ReplaceWindow();
			for (var pump = 0; pump < 5; pump++)
				System.Windows.Forms.Application.DoEvents();
			Assert.Multiple(() => {
				Assert.That(child.Handle, Is.Not.EqualTo(original));
				Assert.That(child.NativePaintCount, Is.Zero, "The new window must not paint over the held picture.");
			});
		}

		// The end of the scope paints the new window
		Assert.That(child.NativePaintCount, Is.EqualTo(1));
	}

	/// <summary>A window destroyed while its paint is held, with no window created in its place during the scope, leaves the hold as it is
	/// destroyed. The hold then names no window, so it neither treats a later window that reuses the handle as already held nor releases
	/// and redraws a window that no longer exists.</summary>
	[Test]
	public void AWindowDestroyedWhileItsPaintIsHeldLeavesTheHold() {
		// A shown panel and child with nothing left to paint
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000), ClientSize = new Size(300, 200) };
		using var parent = new CountingPanel { Dock = DockStyle.Fill };
		using var child = new CountingPanel { Bounds = new Rectangle(10, 10, 120, 60) };
		form.Controls.Add(parent);
		parent.Controls.Add(child);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		var original = child.Handle;

		// The child's window is destroyed inside the scope, the message loop runs, and nothing asks for another window
		using (parent.EnterRenderingScope(RenderingSuppression.Paint)) {
			Assert.That(HeldWindow(child), Is.EqualTo(original), "The scope must hold the child's window.");
			child.DestroyWindow();
			for (var pump = 0; pump < 5; pump++)
				System.Windows.Forms.Application.DoEvents();
			Assert.Multiple(() => {
				Assert.That(child.IsHandleCreated, Is.False, "The fixture needs a window that is not created again.");
				Assert.That(HeldWindow(child), Is.EqualTo(IntPtr.Zero), "The hold must not name a destroyed window.");
			});
		}
	}

	/// <summary>An inner paint scope under an outer redraw scope leaves the release to the outer one, which repaints the whole tree once.</summary>
	[Test]
	public void OuterRedrawScopeRepaintsTheWholeTreeOverAnInnerPaintScope() {
		// A shown panel with nothing left to paint
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000) };
		using var parent = new CountingPanel { Dock = DockStyle.Fill };
		form.Controls.Add(parent);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		parent.ResetCounts();

		// The inner scope ends while the outer one still holds the panel
		using (parent.EnterRenderingScope()) {
			using (parent.EnterRenderingScope(RenderingSuppression.Paint))
				parent.Invalidate(new Rectangle(1, 1, 5, 5));
			System.Windows.Forms.Application.DoEvents();
			Assert.That(parent.PaintCount, Is.Zero);
			Assert.That(parent.EnableRedrawCount, Is.Zero);
		}

		// The outer end repaints the whole panel once
		Assert.Multiple(() => {
			Assert.That(parent.DisableRedrawCount, Is.EqualTo(1));
			Assert.That(parent.EnableRedrawCount, Is.EqualTo(1));
			Assert.That(parent.PaintCount, Is.EqualTo(1));
			Assert.That(parent.LastUpdateRegion, Is.EqualTo(parent.ClientRectangle));
		});
	}

	/// <summary>A user control's and a form's update scopes hold their painting, keep the windows visible and paint the held area once afterwards.</summary>
	[TestCase(false)]
	[TestCase(true)]
	public void UpdateScopeHoldsPaintingUntilItEnds(bool form) {
		// A shown counting control, either a UserControlEx or the client of a FormEx
		using var host = form ? new CountingFormEx() : new Form();
		using var userControl = form ? null : new CountingUserControl { Dock = DockStyle.Fill };
		host.StartPosition = FormStartPosition.Manual;
		host.Location = new Point(-19000, -19000);
		host.Size = new Size(300, 200);
		if (userControl != null)
			host.Controls.Add(userControl);
		host.Show();
		System.Windows.Forms.Application.DoEvents();
		var counter = form ? (IPaintCounter)host : userControl;
		var updatable = form ? (IUpdatable)host : userControl;
		var target = form ? host : (Control)userControl;
		counter.ResetCounts();

		// A request to paint inside the update is held
		var requested = new Rectangle(20, 20, 30, 10);
		using (Tools.Scope.EnterUpdateScope(updatable, FinishedUpdateBehaviour.DoNothing)) {
			target.Invalidate(requested);
			System.Windows.Forms.Application.DoEvents();
			Assert.That(counter.PaintCount, Is.Zero);
			Assert.That(WinAPI.USER32.IsWindowVisible(target.Handle), Is.True);
		}

		// The held area is painted once in the next paint cycle
		System.Windows.Forms.Application.DoEvents();
		Assert.That(counter.PaintCount, Is.EqualTo(1));
		Assert.That(counter.LastUpdateRegion, Is.EqualTo(requested));
	}

	/// <summary>A suspended grid keeps its window visible and paints what changed once its painting resumes.</summary>
	[Test]
	public void SuspendedGridPaintsOnceWhenResumed() {
		// A shown grid with nothing left to paint
		using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-19000, -19000), Size = new Size(300, 200) };
		using var grid = new CountingGrid { Dock = DockStyle.Fill };
		form.Controls.Add(grid);
		form.Show();
		System.Windows.Forms.Application.DoEvents();
		grid.ResetCounts();

		// Two changes while suspended paint nothing
		using (grid.SuspendPainting()) {
			grid.Invalidate(new Rectangle(0, 0, 10, 10));
			System.Windows.Forms.Application.DoEvents();
			grid.Invalidate(new Rectangle(50, 50, 10, 10));
			System.Windows.Forms.Application.DoEvents();
			Assert.That(grid.PaintCount, Is.Zero);
			Assert.That(WinAPI.USER32.IsWindowVisible(grid.Handle), Is.True);
		}

		// The grid paints the area of both changes once in the next paint cycle
		System.Windows.Forms.Application.DoEvents();
		Assert.That(grid.PaintCount, Is.EqualTo(1));
		Assert.That(grid.LastUpdateRegion, Is.EqualTo(new Rectangle(0, 0, 60, 60)));
	}

	private static void RunWithMessageLoop(Func<Form, Task> test) {
		Exception failure = null;
		var completed = false;
		var previous = SynchronizationContext.Current;
		using var context = new WindowsFormsSynchronizationContext();
		using var restore = Tools.Scope.ExecuteOnDispose(() => SynchronizationContext.SetSynchronizationContext(previous));
		SynchronizationContext.SetSynchronizationContext(context);
		using var owner = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-20000, -20000) };
		using var watchdog = new System.Windows.Forms.Timer { Interval = 15000 };
		watchdog.Tick += (_, _) => { failure = new AssertionException("Owned rendering fixture timed out."); owner.Close(); };
		owner.Shown += async (_, _) => {
			using var close = Tools.Scope.ExecuteOnDispose(owner.Close);
			try {
				await test(owner);
				completed = true;
			} catch (Exception error) { failure = error; }
		};
		watchdog.Start();
		System.Windows.Forms.Application.Run(owner);
		Assert.That(failure, Is.Null, failure?.ToString());
		Assert.That(completed, Is.True);
	}

	// Answers the window the control's paint hold names, or zero when nothing holds the control's paint.
	private static IntPtr HeldWindow(Control control) {
		// The scope keeps each control's state in a private table, and the state keeps its hold in a private field
		var states = typeof(ControlRenderingScope).GetField("_states", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
		var lookup = new object[] { control, null };
		if (!(bool)states.GetType().GetMethod("TryGetValue").Invoke(states, lookup))
			return IntPtr.Zero;
		var hold = lookup[1].GetType().GetField("_paintHold", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(lookup[1]);
		return hold == null ? IntPtr.Zero : (IntPtr)hold.GetType().GetProperty("Handle").GetValue(hold);
	}

	private sealed class DefaultHiddenComboBox : ComboBox {
		[DefaultValue(false)]
		public new bool Visible {
			get => base.Visible;
			set => base.Visible = value;
		}
	}

	private sealed class FailingRenderingScope(Control control) : ControlRenderingScope(control) {
		protected override void OnScopeEnd() {
			base.OnScopeEnd();
			throw new InvalidOperationException("Owned rendering override failure.");
		}
	}

	private sealed class CountingRenderingScope(Control control) : ControlRenderingScope(control) {
		public int Finalizations { get; private set; }

		protected override void OnScopeEnd() {
			Finalizations++;
			base.OnScopeEnd();
		}
	}

	// The paint counts a fixture reads from a counting control.
	private interface IPaintCounter {
		int PaintCount { get; }

		Rectangle LastUpdateRegion { get; }

		void ResetCounts();
	}

	// A user control that counts its paints and the area of its last native paint.
	private sealed class CountingUserControl : UserControlEx, IPaintCounter {
		public int PaintCount { get; private set; }

		public Rectangle LastUpdateRegion { get; private set; }

		public void ResetCounts() {
			PaintCount = 0;
			LastUpdateRegion = Rectangle.Empty;
		}

		protected override void WndProc(ref Message message) {
			// Record the update area before the base paints and validates it
			if (message.Msg == WinAPI.USER32.WM_PAINT && WinAPI.USER32.GetUpdateRect(new HandleRef(this, Handle), out var update, false))
				LastUpdateRegion = Rectangle.FromLTRB(update.Left, update.Top, update.Right, update.Bottom);
			base.WndProc(ref message);
		}

		protected override void OnPaint(PaintEventArgs args) {
			PaintCount++;
			base.OnPaint(args);
		}
	}

	// A form that counts its paints and the area of its last native paint.
	private sealed class CountingFormEx : FormEx, IPaintCounter {
		public int PaintCount { get; private set; }

		public Rectangle LastUpdateRegion { get; private set; }

		public void ResetCounts() {
			PaintCount = 0;
			LastUpdateRegion = Rectangle.Empty;
		}

		protected override void WndProc(ref Message message) {
			// Record the update area before the base paints and validates it
			if (message.Msg == WinAPI.USER32.WM_PAINT && WinAPI.USER32.GetUpdateRect(new HandleRef(this, Handle), out var update, false))
				LastUpdateRegion = Rectangle.FromLTRB(update.Left, update.Top, update.Right, update.Bottom);
			base.WndProc(ref message);
		}

		protected override void OnPaint(PaintEventArgs args) {
			PaintCount++;
			base.OnPaint(args);
		}
	}

	// A grid that counts its native paints and their area. A double-buffered control skips OnPaint when its window is off screen, so the native
	// message is counted.
	private sealed class CountingGrid : Sphere10.Framework.Windows.Forms.SourceGrid.Grid {
		public int PaintCount { get; private set; }

		public Rectangle LastUpdateRegion { get; private set; }

		public void ResetCounts() {
			PaintCount = 0;
			LastUpdateRegion = Rectangle.Empty;
		}

		protected override void WndProc(ref Message message) {
			// Record the update area before the base paints and validates it
			if (message.Msg == WinAPI.USER32.WM_PAINT && WinAPI.USER32.GetUpdateRect(new HandleRef(this, Handle), out var update, false)) {
				PaintCount++;
				LastUpdateRegion = Rectangle.FromLTRB(update.Left, update.Top, update.Right, update.Bottom);
			}
			base.WndProc(ref message);
		}
	}

	// A button that counts the paint requests and the clicks its own window procedure receives.
	private sealed class CountingButton : Button {
		public int NativePaintCount { get; private set; }

		public int ClickCount { get; private set; }

		public void ResetCounts() => NativePaintCount = ClickCount = 0;

		protected override void WndProc(ref Message message) {
			// A double-buffered control skips OnPaint when its window is off screen, so the native message is counted
			if (message.Msg == WinAPI.USER32.WM_PAINT)
				NativePaintCount++;
			base.WndProc(ref message);
		}

		protected override void OnClick(EventArgs args) {
			ClickCount++;
			base.OnClick(args);
		}
	}

	private class CountingPanel : Panel {
		public int DisableRedrawCount { get; private set; }
		public int EnableRedrawCount { get; private set; }
		public int LayoutCount { get; private set; }
		public int PaintCount { get; private set; }
		public int NativePaintCount { get; private set; }
		public int PrintClientCount { get; private set; }
		public int EraseCount { get; private set; }
		public int FramePaintCount { get; private set; }
		public Rectangle LastUpdateRegion { get; private set; }

		public void ResetCounts() {
			DisableRedrawCount = EnableRedrawCount = LayoutCount = PaintCount = NativePaintCount = PrintClientCount = EraseCount = FramePaintCount = 0;
			LastUpdateRegion = Rectangle.Empty;
		}

		// Destroys the control's window and creates another, as a style change does.
		public void ReplaceWindow() => RecreateHandle();

		// Destroys the control's window and leaves it without one until something asks for its handle.
		public void DestroyWindow() => DestroyHandle();

		protected override void WndProc(ref Message message) {
			if (message.Msg == WinAPI.USER32.WM_ERASEBKGND)
				EraseCount++;
			if (message.Msg == WinAPI.USER32.WM_NCPAINT)
				FramePaintCount++;

			// BeginPaint clips a fully offscreen HWND to an empty visible area; its native update region is still complete.
			if (message.Msg == 0x000F && WinAPI.USER32.GetUpdateRect(new HandleRef(this, Handle), out var update, false)) {
				NativePaintCount++;
				LastUpdateRegion = Rectangle.FromLTRB(update.Left, update.Top, update.Right, update.Bottom);
			}

			// Themed children can request parent rendering into their own DC without repainting the parent's window.
			if (message.Msg == WinAPI.USER32.WM_PRINTCLIENT)
				PrintClientCount++;

			if (message.Msg == 0x000B) {
				if (message.WParam == IntPtr.Zero)
					DisableRedrawCount++;
				else
					EnableRedrawCount++;
			}
			base.WndProc(ref message);
		}

		protected override void OnLayout(LayoutEventArgs args) {
			LayoutCount++;
			base.OnLayout(args);
		}

		protected override void OnPaint(PaintEventArgs args) {
			PaintCount++;
			base.OnPaint(args);
		}
	}

	private sealed class FailingLayoutPanel : CountingPanel {
		private bool _failEnumeration;
		private bool _failLayout;

		public InvalidOperationException Failure { get; } = new("Controlled control failure.");

		public void FailOnNextEnumeration() => _failEnumeration = true;

		public void FailOnNextLayout() => _failLayout = true;

		protected override ControlCollection CreateControlsInstance() => new FailingControlCollection(this);

		protected override void OnLayout(LayoutEventArgs args) {
			if (_failLayout) {
				_failLayout = false;
				throw Failure;
			}
			base.OnLayout(args);
		}

		private sealed class FailingControlCollection : ControlCollection {
			private readonly FailingLayoutPanel _owner;

			public FailingControlCollection(FailingLayoutPanel owner)
				: base(owner) => _owner = owner;

			public override IEnumerator GetEnumerator() {
				if (_owner._failEnumeration) {
					_owner._failEnumeration = false;
					throw _owner.Failure;
				}
				return base.GetEnumerator();
			}
		}
	}
}
