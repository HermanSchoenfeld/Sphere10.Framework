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
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>
/// Defers layout and drawing for a control tree until its outermost rendering scope ends. The <see cref="RenderingSuppression"/> chosen
/// decides what is held back: the default suspends layout and native redraw, which must end before the thread returns to the message loop,
/// while <see cref="RenderingSuppression.Paint"/> holds paint requests and leaves the windows able to take input, so it may span an await.
/// </summary>
public class ControlRenderingScope : WinFormsSyncDisposableBase, IScope {
	// Native callbacks share this registration identity while controls are added, moved or recreated.
	private const int SetRedrawMessage = 0x000B;
	private static readonly ConditionalWeakTable<Control, RenderingState> _states = new();
	private static readonly PropertyDescriptor _visibleProperty = TypeDescriptor.GetProperties(typeof(Control))[nameof(Control.Visible)];
	private readonly int _threadId;
	private readonly RenderingSuppression _suppression;
	private readonly bool _repaintImmediately;
	private readonly List<RenderingState> _participants = new();
	private bool _ended;

	/// <summary>Suspends layout and native redraw of the control tree, painting it at once when the scope ends.</summary>
	public ControlRenderingScope(Control control)
		: this(control, RenderingSuppression.Default, true) {
	}

	/// <summary>Suspends layout and native redraw of the control tree.</summary>
	/// <param name="repaintImmediately">Whether to paint the final invalidated controls immediately rather than in the next native paint cycle.</param>
	public ControlRenderingScope(Control control, bool repaintImmediately)
		: this(control, RenderingSuppression.Default, repaintImmediately) {
	}

	/// <summary>Holds back what <paramref name="suppression"/> names over the control tree until the outermost scope over it ends.</summary>
	/// <param name="suppression">What to hold back; it must include <see cref="RenderingSuppression.Redraw"/> or <see cref="RenderingSuppression.Paint"/>.</param>
	/// <param name="repaintImmediately">Whether to paint the final invalidated controls immediately rather than in the next native paint cycle.</param>
	public ControlRenderingScope(Control control, RenderingSuppression suppression, bool repaintImmediately) {
		Guard.ArgumentNotNull(control, nameof(control));
		Guard.Argument(!control.IsDisposed && !control.Disposing, nameof(control), "Cannot defer rendering of a disposed control.");
		Guard.Argument((suppression & (RenderingSuppression.Redraw | RenderingSuppression.Paint)) != 0, nameof(suppression),
			"A rendering scope holds back redraw or paint.");
		Guard.Ensure(!control.InvokeRequired, "Rendering scopes must be entered on the control's UI thread.");
		_suppression = suppression;
		_repaintImmediately = repaintImmediately;
		_threadId = Environment.CurrentManagedThreadId;
		var entered = false;
		using var rollback = Tools.Scope.ExecuteOnDispose(() => {
			if (entered)
				return;
			_ended = true;
			foreach (var participant in _participants)
				Tools.Exceptions.ExecuteIgnoringException(() => {
					if (participant.Leave(this))
						participant.Restore();
				});
		});
		Include(control);
		entered = true;
	}

	// Native controls remain on their creating UI thread, including asynchronous disposal.
	protected override void DisposeInternal() => OnScopeEnd();

	// Release rendering suppression and complete the control tree's deferred layout.
	protected virtual void OnScopeEnd() {
		Guard.Ensure(Environment.CurrentManagedThreadId == _threadId, "Rendering scopes must be disposed on their creating UI thread.");
		if (_ended)
			return;
		_ended = true;
		var releasing = _participants.Where(participant => participant.Leave(this)).ToArray();
		var errors = new List<Exception>();
		// Resume parents before their children, and restore every participant even when a custom control fails.
		foreach (var participant in releasing)
			Tools.Exceptions.ExecuteCapturingException(participant.ResumeLayout, errors);
		foreach (var participant in releasing)
			Tools.Exceptions.ExecuteCapturingException(participant.Restore, errors);
		foreach (var participant in releasing)
			Tools.Exceptions.ExecuteCapturingException(participant.SynchronizeNativeLayout, errors);
		if (errors.Count > 0)
			ExceptionDispatchInfo.Capture(errors[0]).Throw();

		// A window whose native redraw was off missed every change, so the tree is painted again whole. Reparenting can move a released subtree
		// outside the original root (for example, an undocked screen), so paint its current root once, while controls still owned by another
		// rendering scope remain suppressed.
		var released = releasing
			.Where(participant => !participant.Control.IsDisposed && !participant.Control.Disposing && !IsSuppressed(participant.Control))
			.ToArray();
		var repainting = new HashSet<Control>(released.Where(participant => participant.RepaintsWhole).Select(participant => participant.Control), ReferenceEqualityComparer.Instance);
		foreach (var control in repainting) {
			var ancestor = control.Parent;
			while (ancestor != null && !repainting.Contains(ancestor))
				ancestor = ancestor.Parent;
			if (ancestor == null)
				control.Invalidate(true);
		}

		// A window whose paint requests were held repaints only the area they covered, so an update that changed nothing paints nothing.
		foreach (var participant in released.Where(participant => !participant.RepaintsWhole && !participant.HeldPaint.IsEmpty))
			participant.Control.Invalidate(participant.HeldPaint);

		// Painting immediately paints every released window, parents before children, in one pass. This includes areas invalidated during the
		// scope that never reached a paint request, so the whole change appears in one frame rather than over the following paint cycles.
		if (_repaintImmediately)
			foreach (var participant in released)
				if (!participant.Control.IsDisposed && !participant.Control.Disposing && participant.Control.IsHandleCreated)
					participant.Control.Update();
	}

	private void Include(Control control) {
		if (control.IsDisposed || control.Disposing)
			return;
		var state = _states.GetValue(control, item => new RenderingState(item));
		if (_participants.Contains(state))
			return;
		_participants.Add(state);
		state.Enter(this);
		foreach (Control child in control.Controls)
			Include(child);
	}

	private static bool IsSuppressed(Control control) {
		for (var current = control; current != null; current = current.Parent)
			if (_states.TryGetValue(current, out var state) && state.IsActive)
				return true;
		return false;
	}

	#region Inner Types

	// Track the scopes sharing one control's suppression. The control holds back what any of them asked for until the last one leaves.
	private sealed class RenderingState {
		private readonly Control _control;
		private readonly HashSet<ControlRenderingScope> _scopes = new(ReferenceEqualityComparer.Instance);
		private RenderingSuppression _applied;
		private IntPtr _suppressedHandle;
		private PaintHold _paintHold;
		private bool _layoutResumed;

		// Watches one control for the scopes over it.
		public RenderingState(Control control) => _control = control;

		// The control whose rendering is held back.
		public Control Control => _control;

		// Whether any scope still holds the control.
		public bool IsActive => _scopes.Count > 0;

		// Whether the control's native redraw was off, so it must be painted again whole.
		public bool RepaintsWhole { get; private set; }

		// The client area whose paint requests were held, in the control's coordinates.
		public Rectangle HeldPaint { get; private set; }

		// Adds a scope; the first one starts watching the control, and each adds the suppression it asks for.
		public bool Enter(ControlRenderingScope scope) {
			if (!_scopes.Add(scope))
				return false;
			if (_scopes.Count == 1) {
				_applied = 0;
				_layoutResumed = false;
				RepaintsWhole = false;
				HeldPaint = Rectangle.Empty;
				_control.HandleCreated += HandleCreated;
				_control.ControlAdded += ControlAdded;
				_control.VisibleChanged += VisibleChanged;
			}
			var adding = scope._suppression & ~_applied;
			_applied |= adding;
			if (adding.HasFlag(RenderingSuppression.Layout))
				_control.SuspendLayout();
			if (adding.HasFlag(RenderingSuppression.Redraw))
				SuppressRedraw();
			if (adding.HasFlag(RenderingSuppression.Paint))
				HoldPaint();
			return true;
		}

		// Removes a scope and answers whether it was the last, which then releases the control.
		public bool Leave(ControlRenderingScope scope) {
			if (!_scopes.Remove(scope) || IsActive)
				return false;
			_control.HandleCreated -= HandleCreated;
			_control.ControlAdded -= ControlAdded;
			_control.VisibleChanged -= VisibleChanged;
			return true;
		}

		// Lays the control out again, parents first.
		public void ResumeLayout() {
			if (!_applied.HasFlag(RenderingSuppression.Layout) || _control.IsDisposed || _control.Disposing)
				return;
			_control.ResumeLayout(true);
			_layoutResumed = true;
		}

		// Gives back native redraw and the paint requests, and balances a layout that ResumeLayout did not reach.
		public void Restore() {
			if (_control.IsDisposed || _control.Disposing)
				return;
			using var restore = Tools.Scope.ExecuteOnDispose(() => {
				RestoreRedraw();
				ReleasePaint();
			});
			if (_applied.HasFlag(RenderingSuppression.Layout) && !_layoutResumed) {
				_layoutResumed = true;
				_control.ResumeLayout(false);
			}
		}

		// Refreshes a tab control's cached page area when the native one moved during the scope.
		public void SynchronizeNativeLayout() {
			if (_control is not TabControl { IsDisposed: false, Disposing: false, IsHandleCreated: true, Alignment: TabAlignment.Top, SelectedTab: { } page } tabs)
				return;
			if (!tabs.Visible || IsSuppressed(tabs) || _visibleProperty.ShouldSerializeValue(page))
				return;
			var native = new WinAPI.RECT { Left = 0, Top = 0, Right = tabs.ClientSize.Width, Bottom = tabs.ClientSize.Height };
			WinAPI.USER32.SendMessage(new HandleRef(tabs, tabs.Handle), WinAPI.COMCTL32.TCM_ADJUSTRECT, IntPtr.Zero, ref native);
			if (tabs.DisplayRectangle == Rectangle.FromLTRB(native.Left, native.Top, native.Right, native.Bottom))
				return;
			// WinForms can cache DisplayRectangle in OnResize before comctl32 handles WM_SIZE. Reapply the existing
			// nonvirtual image metadata to refresh that parent cache, preserving the key/index mode and custom Text setters.
			if (!string.IsNullOrEmpty(page.ImageKey))
				page.ImageKey = page.ImageKey;
			else
				page.ImageIndex = page.ImageIndex;
		}

		// Turns native redraw back on, keeping a control's own request to stay hidden.
		private void RestoreRedraw() {
			if (_suppressedHandle != IntPtr.Zero && _control.IsHandleCreated && _control.Handle == _suppressedHandle) {
				// The base designer descriptor observes the control's own visibility request, including under a hidden parent.
				var visible = !_visibleProperty.ShouldSerializeValue(_control);
				Tools.Windows.Win32.SendMessage(new HandleRef(_control, _suppressedHandle), SetRedrawMessage, 1, 0);
				// WM_SETREDRAW enables WS_VISIBLE. Preserve an explicit Hide without hiding children of a retained tab.
				if (!visible)
					WinAPI.USER32.ShowWindow(_suppressedHandle, WinAPI.USER32.ShowWindowCommands.Hide);
			}
			_suppressedHandle = IntPtr.Zero;
		}

		// Stops holding the window's paint requests and keeps the area they covered for the final repaint.
		private void ReleasePaint() {
			if (_paintHold == null)
				return;
			HeldPaint = _paintHold.Held;
			var handle = _paintHold.Handle;
			if (handle != IntPtr.Zero)
				_paintHold.ReleaseHandle();
			// A window created during the hold has never been painted, so it is invalidated whole. A held frame (a border) is invalidated
			// again, so the final paint draws it with the client area.
			var current = handle != IntPtr.Zero && _control.IsHandleCreated && _control.Handle == handle;
			if (current && _paintHold.Created)
				HeldPaint = new Rectangle(Point.Empty, _control.ClientSize);
			if (current && (_paintHold.HeldFrame || _paintHold.Created))
				WinAPI.USER32.RedrawWindow(new HandleRef(_control, handle), IntPtr.Zero, IntPtr.Zero,
					WinAPI.USER32.RedrawWindowFlags.RDW_FRAME | WinAPI.USER32.RedrawWindowFlags.RDW_INVALIDATE | WinAPI.USER32.RedrawWindowFlags.RDW_NOCHILDREN);
			_paintHold = null;
		}

		// Turns native redraw off for the control's current window, once per window.
		private void SuppressRedraw() {
			RepaintsWhole = true;
			if (!_control.IsHandleCreated || !_control.Visible)
				return;
			if (_suppressedHandle == _control.Handle)
				return;
			_suppressedHandle = _control.Handle;
			Tools.Windows.Win32.SendMessage(new HandleRef(_control, _suppressedHandle), SetRedrawMessage, 0, 0);
		}

		// Holds the paint requests of the control's current window, moving to a recreated window and keeping what the old one held.
		private void HoldPaint(bool created = false) {
			_paintHold ??= new PaintHold();
			if (!_control.IsHandleCreated || _paintHold.Handle == _control.Handle)
				return;
			if (_paintHold.Handle != IntPtr.Zero)
				_paintHold.ReleaseHandle();
			_paintHold.AssignHandle(_control.Handle);
			_paintHold.Created = created;
		}

		// A window created during the scope joins the suppression the control already holds.
		private void HandleCreated(object sender, EventArgs args) {
			if (_applied.HasFlag(RenderingSuppression.Redraw))
				SuppressRedraw();
			if (_applied.HasFlag(RenderingSuppression.Paint))
				HoldPaint(created: true);
		}

		// A window shown during the scope has its native redraw turned off.
		private void VisibleChanged(object sender, EventArgs args) {
			if (_applied.HasFlag(RenderingSuppression.Redraw))
				SuppressRedraw();
		}

		// A child added during the scope joins every scope over the control.
		private void ControlAdded(object sender, ControlEventArgs args) {
			foreach (var scope in _scopes.ToArray())
				scope.Include(args.Control);
		}
	}

	// Answers a window's paint requests without painting, so it keeps its last frame and its native visibility and input, and records the area
	// each request covered. A request to paint the window's frame (a border) is held too, because a window shown during the hold draws its
	// frame over the held picture.
	//
	// The hold joins the window's subclass list (SetWindowSubclass) and is not a NativeWindow. A tool tip registers its control in the same
	// list, and members of the list leave in any order. A NativeWindow assigned to the handle replaces the window procedure instead, and
	// one released after a tool tip had registered the control left the window with the default procedure, so the control neither painted
	// nor took input again. One released over a tool tip registered earlier took the tool tip's procedure off the window with it.
	private sealed class PaintHold {
		// Identifies the hold among the procedures in a window's subclass list.
		private const nuint SubclassId = 1;

		// The list holds the native entry point of this delegate, so the hold keeps it alive for as long as it is in a list.
		private readonly WinAPI.COMCTL32.SubclassProc _procedure;

		// Prepares the procedure the hold adds to a window's subclass list.
		public PaintHold() => _procedure = HoldPaintRequests;

		// The window whose paint requests are held, or zero.
		public IntPtr Handle { get; private set; }

		// The union of the areas the held requests covered, in client coordinates.
		public Rectangle Held { get; private set; }

		// Whether a request to paint the frame was held.
		public bool HeldFrame { get; private set; }

		// Whether the window was created during the hold, so it has never been painted.
		public bool Created { get; set; }

		// Starts holding a window's paint requests. A window that refuses the subclass keeps painting as it would without a hold.
		public void AssignHandle(IntPtr handle)
			=> Handle = WinAPI.COMCTL32.SetWindowSubclass(new HandleRef(this, handle), _procedure, SubclassId, UIntPtr.Zero) ? handle : IntPtr.Zero;

		// Stops holding the window's paint requests and leaves the other members of its subclass list in place.
		public void ReleaseHandle() {
			// A hold without a window has no list to leave
			if (Handle == IntPtr.Zero)
				return;

			// A window that is already gone has dropped its list, which leaves nothing to remove
			var handle = Handle;
			Handle = IntPtr.Zero;
			WinAPI.COMCTL32.RemoveWindowSubclass(new HandleRef(this, handle), _procedure, SubclassId);
		}

		// Validates a paint request after recording its area, and answers an erase as done.
		private IntPtr HoldPaintRequests(IntPtr window, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr referenceData) {
			switch ((int)message) {
				case WinAPI.USER32.WM_PAINT:
					var handle = new HandleRef(this, window);
					if (WinAPI.USER32.GetUpdateRect(handle, out var update, false)) {
						var area = Rectangle.FromLTRB(update.Left, update.Top, update.Right, update.Bottom);
						Held = Held.IsEmpty ? area : Rectangle.Union(Held, area);
					}
					WinAPI.USER32.ValidateRect(handle, IntPtr.Zero);
					return IntPtr.Zero;
				case WinAPI.USER32.WM_ERASEBKGND:
					return (IntPtr)1;
				case WinAPI.USER32.WM_NCPAINT:
					HeldFrame = true;
					return IntPtr.Zero;
				case WinAPI.USER32.WM_NCDESTROY:
					// The window leaves the hold before it is destroyed, as a NativeWindow released its handle
					ReleaseHandle();
					break;
			}
			return WinAPI.COMCTL32.DefSubclassProc(window, message, wParam, lParam);
		}
	}

	#endregion
}
