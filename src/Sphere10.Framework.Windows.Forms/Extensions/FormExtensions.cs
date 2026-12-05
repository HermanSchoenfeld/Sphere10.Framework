// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Windows;


namespace Sphere10.Framework;

public static class FormExtensions {

	public static void ShowInactiveTopmost(this Form frm) {
		WinAPI.USER32.ShowWindow(frm.Handle, WinAPI.USER32.ShowWindowCommands.ShowNoActivate);
		WinAPI.USER32.SetWindowPos(frm.Handle, WinAPI.USER32.HWND_TOPMOST, frm.Left, frm.Top, frm.Width, frm.Height, WinAPI.USER32.SetWindowPosFlags.SWP_NOACTIVATE);
	}

#if !NET9_0_OR_GREATER
	/// <summary>
	/// Shows <paramref name="form"/> as a modal dialog after the current UI message completes and returns its result when it closes,
	/// as <c>Form.ShowDialogAsync</c> does from .NET 9. On .NET 9 and later the form's own method is used.
	/// </summary>
	public static Task<DialogResult> ShowDialogAsync(this Form form) => ShowDialogAsync(form, null);

	/// <inheritdoc cref="ShowDialogAsync(Form)" />
	public static Task<DialogResult> ShowDialogAsync(this Form form, IWin32Window owner) {
		Guard.ArgumentNotNull(form, nameof(form));
		var context = SynchronizationContext.Current;
		Guard.Ensure(context != null, "A dialog can only be shown asynchronously from a UI thread.");
		var completion = new TaskCompletionSource<DialogResult>(TaskCreationOptions.RunContinuationsAsynchronously);
		context.Post(_ => {
			try {
				completion.SetResult(form.ShowDialog(owner));
			} catch (Exception error) {
				completion.SetException(error);
			}
		}, null);
		return completion.Task;
	}
#endif


}

