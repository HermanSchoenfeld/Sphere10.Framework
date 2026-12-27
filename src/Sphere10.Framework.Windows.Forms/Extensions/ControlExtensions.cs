// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using System.Drawing;
using Sphere10.Framework.Windows.Forms;

namespace Sphere10.Framework;

public static class ControlExtensions {
	// TKey is control to drag, TValue is a flag used while dragging
	private static Dictionary<Control, bool> draggables = new Dictionary<Control, bool>();
	private static System.Drawing.Size mouseOffset;
	private static readonly Type[] NeverDisableTypes = new[] { typeof(GroupBox), typeof(Form), typeof(ValidationIndicator) };

	/// <summary>Defers layout and drawing for this control tree; nested scopes render only when the outermost scope ends.</summary>
	public static ControlRenderingScope EnterRenderingScope(this Control control) => new(control);

	/// <summary>Defers layout and drawing, optionally leaving the final paint to the next native paint cycle.</summary>
	public static ControlRenderingScope EnterRenderingScope(this Control control, bool repaintImmediately) => new(control, repaintImmediately);

	/// <summary>Holds back what <paramref name="suppression"/> names for this control tree until the outermost scope over it ends.</summary>
	public static ControlRenderingScope EnterRenderingScope(this Control control, RenderingSuppression suppression, bool repaintImmediately = true)
		=> new(control, suppression, repaintImmediately);

	/// <summary>Defers layout of this control tree and lays it out once when the scope ends, without suspending its painting.</summary>
	public static ControlLayoutScope EnterLayoutScope(this Control control) => new(control);

	public static bool TryGetParentForm(this Control control, out Form parent) {
		while (control != null) {
			if (control is Form form) {
				parent = form;
				return true;
			}
			control = control.Parent;
		}
		parent = null;
		return false;
	}

	public static IEnumerable<string> GetControlPath(this Control c) {
		yield return c.Name;

		if (c.Parent != null) {
			Control parent = c.Parent;

			while (parent != null) {
				yield return parent.Name;
				parent = parent.Parent;
			}
		}
	}

	/// <summary>
	/// Searches this control to find a control with the name specified.
	/// </summary>
	/// <param name="control">The Control in which to begin searching.</param>
	/// <param name="id">The ID of the control to be found.</param>
	/// <param name="recursive">Whether to search child control's recursively.</param>
	/// <returns>The control if it is found or null if it is not.</returns>
	public static Control FindControl(this Control control, string id, bool recursive) {
		Control controlFound;
		if (control != null) {
			if (recursive) {
				controlFound = control.FindControl(id, recursive);
				if (controlFound != null) {
					return controlFound;
				}
			}

			foreach (Control c in control.Controls) {
				controlFound = c.FindControl(id, recursive);

				if (controlFound != null) {
					return controlFound;
				}
			}
		}

		return null;
	}

	public static void RemoveAllControls(this Control control) {
		try {
			control.SuspendLayout();
			while (control.Controls.Count > 0) {
				control.Controls.Remove(control.Controls[0]);
			}
		} finally {
			control.ResumeLayout();
		}
	}

	/// <summary>
	/// Simulates a transparent background by getting the parent control
	/// to paint its background and foreground into the specified Graphics 
	/// at the specified location
	/// </summary>
	/// <param name="g">The Graphics used to paint the background</param>
	/// <param name="clipRect">The Rectangle that represents the rectangle 
	/// in which to paint</param>
	public static void PaintTransparentBackground(this Control control, Graphics g, Rectangle clipRect) {
		// check if we have a parent
		if (control.Parent != null) {
			// convert the clipRects coordinates from ours to our parents
			clipRect.Offset(control.Location);

			PaintEventArgs e = new PaintEventArgs(g, clipRect);

			// save the graphics state so that if anything goes wrong 
			// we're not fubar
			GraphicsState state = g.Save();

			try {
				// move the graphics object so that we are drawing in 
				// the correct place
				g.TranslateTransform((float)-control.Location.X, (float)-control.Location.Y);

				// draw the parents background and foreground

				Tools.Reflection.InvokeMethod(control, "InvokePaintBackground", control.Parent, e);
				Tools.Reflection.InvokeMethod(control, "InvokePaint", control.Parent, e);

				return;
			} finally {
				// reset everything back to where they were before
				g.Restore(state);
				clipRect.Offset(-control.Location.X, -control.Location.Y);
			}
		}

		// we don't have a parent, so fill the rect with
		// the default control color
		g.FillRectangle(SystemBrushes.Control, clipRect);
	}

	public static PointF GetCenterPoint(this Control control) => new PointF(control.Width / 2, control.Height / 2 - 1);

	/// <summary>
	/// Keeps the control exactly as tall as the reference, as a button beside a text box or combo box should be, now and after every rescaling.
	/// A single-line box takes its height from its font while a button keeps the height its designer scaled, so no fixed size matches at
	/// every display scale. The width is unaffected, so an auto-sized button still fits its text. Call it once, after the designer.
	/// The reference must size itself, as a single-line text or combo box does; one that fills a layout row the control also sizes grows with
	/// every pass (21 November 2026: a path box docked to fill its table row grew its Find button to 330 pixels).
	/// </summary>
	public static void KeepHeightOf(this Control control, Control reference) {
		Guard.ArgumentNotNull(control, nameof(control));
		Guard.ArgumentNotNull(reference, nameof(reference));
		void Apply(object sender, EventArgs args) {
			var height = reference.Height;
			if (control.MinimumSize.Height == height && control.MaximumSize.Height == height)
				return;
			// Setting a maximum clips the current bounds to it, where a zero width means no limit only to layout: a zero width cut a
			// fixed-size browse button to nothing. An unlimited width is therefore a large one, small enough that rescaling cannot overflow it.
			var maximumWidth = control.MaximumSize.Width > 0 ? control.MaximumSize.Width : short.MaxValue;
			control.MinimumSize = new Size(control.MinimumSize.Width, height);
			control.MaximumSize = new Size(maximumWidth, height);
			control.Height = height;
		}
		reference.SizeChanged += Apply;
		control.SizeChanged += Apply;
		Apply(null, EventArgs.Empty);
	}

	/// <summary>
	/// Keeps the control vertically centred on the reference, as a label beside the box it names should be, now and after every rescaling.
	/// Labels and boxes placed at fixed designer positions drift apart on a scaled display, because a label's height follows its text and a
	/// box's its own rules. Both must share a parent that does not arrange them itself; in a flow or table layout, anchor the label to the
	/// left only instead. Call it once, after the designer.
	/// </summary>
	public static void KeepCentredOn(this Control control, Control reference) {
		Guard.ArgumentNotNull(control, nameof(control));
		Guard.ArgumentNotNull(reference, nameof(reference));
		Guard.Argument(ReferenceEquals(control.Parent, reference.Parent), nameof(reference), "The control and its reference must share a parent.");
		void Apply(object sender, EventArgs args) {
			var top = reference.Top + (reference.Height - control.Height) / 2;
			if (control.Top != top)
				control.Top = top;
		}
		reference.SizeChanged += Apply;
		reference.LocationChanged += Apply;
		control.SizeChanged += Apply;
		Apply(null, EventArgs.Empty);
	}

	/// <summary>
	/// Runs <paramref name="action"/> on the control's UI thread and returns once it has run, inline when the caller is already on that thread.
	/// A control without a window handle dispatches through the most recent open form that has one, and the call throws
	/// <see cref="InvalidOperationException"/> when no open form has a handle.
	/// </summary>
	public static void InvokeEx(this Control control, Action action) {
		// A form that is open without a handle (one loaded by hand or already disposed) is skipped, because it cannot dispatch
		var invoker = GetInvoker(control);
		if (invoker.InvokeRequired)
			invoker.Invoke(action);
		else
			action();
	}

	/// <summary>
	/// Queues <paramref name="action"/> to the control's UI thread and returns at once. A control without a window handle dispatches through
	/// the most recent open form that has one, and the call throws <see cref="InvalidOperationException"/> when no open form has a handle.
	/// </summary>
	public static void BeginInvokeEx(this Control control, Action action) => GetInvoker(control).BeginInvoke(action);

	/// <summary>
	/// Awaitably invokes <paramref name="asyncFunc"/> on the control's UI thread. Mirrors <see cref="InvokeEx"/> for async callbacks.
	/// </summary>
	public static Task<T> InvokeAsyncEx<T>(this Control control, Func<CancellationToken, Task<T>> asyncFunc, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(control, nameof(control));
		Guard.ArgumentNotNull(asyncFunc, nameof(asyncFunc));
		if (cancellationToken.IsCancellationRequested)
			return Task.FromCanceled<T>(cancellationToken);
		var Invoker = GetAsyncInvoker(control);
		return Invoker.InvokeAsync<T>(Token => new ValueTask<T>(asyncFunc(Token)), cancellationToken);
	}

	/// <summary>
	/// Awaitably invokes <paramref name="asyncFunc"/> on the control's UI thread. Non-generic counterpart of <see cref="InvokeAsyncEx{T}"/>.
	/// </summary>
	public static Task InvokeAsyncEx(this Control control, Func<CancellationToken, Task> asyncFunc, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(control, nameof(control));
		Guard.ArgumentNotNull(asyncFunc, nameof(asyncFunc));
		if (cancellationToken.IsCancellationRequested)
			return Task.FromCanceled(cancellationToken);
		var Invoker = GetAsyncInvoker(control);
		return Invoker.InvokeAsync(Token => new ValueTask(asyncFunc(Token)), cancellationToken);
	}

#if !NET9_0_OR_GREATER
	/// <summary>Runs <paramref name="callback"/> on the control's UI thread and completes when it has run, as <c>Control.InvokeAsync</c> does from .NET 9.</summary>
	public static Task InvokeAsync(this Control control, Action callback, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(callback, nameof(callback));
		return control.InvokeAsync(_ => {
			callback();
			return default;
		}, cancellationToken);
	}

	/// <summary>Runs <paramref name="callback"/> on the control's UI thread and returns its result, as <c>Control.InvokeAsync</c> does from .NET 9.</summary>
	public static Task<T> InvokeAsync<T>(this Control control, Func<T> callback, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(callback, nameof(callback));
		return control.InvokeAsync(_ => new ValueTask<T>(callback()), cancellationToken);
	}

	/// <summary>Runs the asynchronous <paramref name="callback"/> on the control's UI thread and completes when it does, as <c>Control.InvokeAsync</c> does from .NET 9.</summary>
	public static async Task InvokeAsync(this Control control, Func<CancellationToken, ValueTask> callback, CancellationToken cancellationToken = default) {
		await control.InvokeAsync(async token => {
			await callback(token).ConfigureAwait(false);
			return true;
		}, cancellationToken).ConfigureAwait(false);
	}

	/// <summary>Runs the asynchronous <paramref name="callback"/> on the control's UI thread and returns its result, as <c>Control.InvokeAsync</c> does from .NET 9.</summary>
	public static async Task<T> InvokeAsync<T>(this Control control, Func<CancellationToken, ValueTask<T>> callback, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(control, nameof(control));
		Guard.ArgumentNotNull(callback, nameof(callback));
		cancellationToken.ThrowIfCancellationRequested();
		var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
		using var registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken), useSynchronizationContext: false);
		control.BeginInvoke(async () => {
			try {
				completion.TrySetResult(await callback(cancellationToken).ConfigureAwait(false));
			} catch (Exception error) {
				completion.TrySetException(error);
			}
		});
		return await completion.Task.ConfigureAwait(false);
	}
#endif

	// Answers the control for an awaitable dispatch, which a disposed control refuses.
	private static Control GetAsyncInvoker(Control Control) {
		// A disposed control is refused before any form is chosen in its place
		ObjectDisposedException.ThrowIf(Control.IsDisposed, Control);
		return GetInvoker(Control);
	}

	// Answers the control when it has a window handle, otherwise the most recent open form that has one.
	private static Control GetInvoker(Control control) {
		// Only a window can dispatch, and Application.OpenForms also lists forms without one. A form whose OnLoad ran before it had a handle
		// stays listed even after it is disposed, and dispatching through it recursed until the stack overflowed (22 December 2026)
		if (control.IsHandleCreated)
			return control;
		var invoker = System.Windows.Forms.Application.OpenForms.Cast<Form>().Reverse().FirstOrDefault(form => form.IsHandleCreated && !form.IsDisposed);
		Guard.Ensure(invoker != null, "An open form with a window handle is required to invoke on the UI thread.");
		return invoker;
	}

	public static void EnableChildren(this Control control, bool enabled, params Control[] preserveControls)
		=> EnableChildrenInternal(control, 0, enabled, new HashSet<Control>(preserveControls));

	private static void EnableChildrenInternal(this Control control, int nestingLevel, bool enabled, HashSet<Control> preserveControls) {
		IDictionary<Control, bool> controlStates = null;
		if (nestingLevel == 0) {
			controlStates = preserveControls.ToDictionary(c => c, c => c.Enabled);
		}

		foreach (Control child in control.Controls) {
			if (!preserveControls.Contains(child)) {
				if (!child.GetType().IsIn(NeverDisableTypes)) {
					child.Enabled = enabled;
				}
				child.EnableChildrenInternal(nestingLevel + 1, enabled, preserveControls);
			}
		}
		if (nestingLevel == 0) {
			preserveControls.Update(c => c.Enabled = controlStates[c]);
		}
	}

	/// <summary>
	/// Enabling/disabling dragging for control
	/// </summary>
	public static void Draggable(this Control control, bool Enable) {
		if (Enable) {
			// enable drag feature
			if (draggables.ContainsKey(control)) {
				// return if control is already draggable
				return;
			}
			// 'false' - initial state is 'not dragging'
			draggables.Add(control, false);

			// assign required event handlersnnn
			control.MouseDown += new MouseEventHandler(control_MouseDown);
			control.MouseUp += new MouseEventHandler(control_MouseUp);
			control.MouseMove += new MouseEventHandler(control_MouseMove);
		} else {
			// disable drag feature
			if (!draggables.ContainsKey(control)) {
				// return if control is not draggable
				return;
			}
			// remove event handlers
			control.MouseDown -= control_MouseDown;
			control.MouseUp -= control_MouseUp;
			control.MouseMove -= control_MouseMove;
			draggables.Remove(control);
		}
	}

	static void control_MouseDown(object sender, MouseEventArgs e) {
		mouseOffset = new System.Drawing.Size(e.Location);
		// turning on dragging
		draggables[(Control)sender] = true;
	}
	static void control_MouseUp(object sender, MouseEventArgs e) {
		// turning off dragging
		draggables[(Control)sender] = false;
	}
	static void control_MouseMove(object sender, MouseEventArgs e) {
		// only if dragging is turned on
		if (draggables[(Control)sender] == true) {
			// calculations of control's new position
			System.Drawing.Point newLocationOffset = e.Location - mouseOffset;
			((Control)sender).Left += newLocationOffset.X;
			((Control)sender).Top += newLocationOffset.Y;
		}
	}
}

