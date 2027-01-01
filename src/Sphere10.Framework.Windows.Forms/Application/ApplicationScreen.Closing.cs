// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

// Closing: the question a screen answers before its host closes it. The host asks when the screen's tab or window closes, when Close All
// or Close Others takes it, when the application exits, and when a transition destroys it (another screen replacing a multi-instance
// screen in single view, a change to single view, its block being unregistered). A screen that is only hidden is not asked. A screen with
// edits overrides HasUnsavedChanges and SaveChangesAsync and the base asks Save, Discard or Cancel; a screen with another question
// overrides ConfirmCloseAsync.
public partial class ApplicationScreen {
	// Whether this screen's close question is open, which keeps the screen where it is until it is answered.
	private bool _answeringClose;

	/// <summary>Whether the screen holds edits that closing it would lose. While it does, <see cref="ConfirmCloseAsync"/> asks whether to
	/// save or discard them before the host closes the screen.</summary>
	[Browsable(false)]
	public virtual bool HasUnsavedChanges => false;

	/// <summary>The question <see cref="AskUnsavedChangesAsync"/> shows. A screen overrides it to name what it edits.</summary>
	protected virtual string UnsavedChangesText
		=> $"{Title} has changes that are not saved.{Environment.NewLine}{Environment.NewLine}Save the changes, or discard them?";

	/// <summary>Asked by the host before it closes this screen, after the screen's <see cref="OnHide"/> guard allowed it. Return false to keep
	/// the screen open. The base returns true unless <see cref="HasUnsavedChanges"/>; then it asks through
	/// <see cref="AskUnsavedChangesAsync"/>, saves through <see cref="SaveChangesAsync"/> when the answer is Save, and keeps the screen open
	/// when the answer is Cancel or the save left changes behind. An answer of true does not close the screen: the host closes it only when
	/// every screen it asked agreed, so a screen discards nothing here.</summary>
	/// <param name="cancellationToken">Cancelled when the host withdraws the close.</param>
	protected virtual async Task<bool> ConfirmCloseAsync(CancellationToken cancellationToken) {
		// A screen without edits closes unasked.
		if (!HasUnsavedChanges)
			return true;
		switch (await AskUnsavedChangesAsync(cancellationToken)) {
			case UnsavedChangesAnswer.Discard:
				return true;
			case UnsavedChangesAnswer.Save:
				// A failed save is reported as any command's failure is, and leaves the changes and the screen.
				await ExecuteUiActionAsync("Save Changes", () => SaveChangesAsync(cancellationToken), true);
				return !HasUnsavedChanges;
			default:
				return false;
		}
	}

	/// <summary>Asks the user what to do with the unsaved changes, in a dialog with Save, Discard and Cancel that shows
	/// <see cref="UnsavedChangesText"/>.</summary>
	protected virtual async Task<UnsavedChangesAnswer> AskUnsavedChangesAsync(CancellationToken cancellationToken) {
		// A screen its host keeps off screen has no window of its own, so the host's window owns the question.
		var owner = FindForm() ?? (Host as Control)?.FindForm() ?? Form.ActiveForm;
		return await DialogEx.ShowAsync(owner, SystemIconType.Question, "Unsaved Changes", UnsavedChangesText, DialogExResult.Button2, cancellationToken, "&Save", "&Discard", "Cancel") switch {
			DialogExResult.Button1 => UnsavedChangesAnswer.Save,
			DialogExResult.Button2 => UnsavedChangesAnswer.Discard,
			_ => UnsavedChangesAnswer.Cancel
		};
	}

	/// <summary>Saves the edits <see cref="HasUnsavedChanges"/> reports, for the Save answer of the close question. A save that fails
	/// throws; the failure is reported through <see cref="ReportActionErrorAsync"/> and the screen stays open.</summary>
	protected virtual Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

	// Asks the screen whether its host may close it. A screen whose question is open already is not asked again and stays.
	internal async Task<bool> NotifyClosingAsync(CancellationToken cancellationToken) {
		cancellationToken.ThrowIfCancellationRequested();
		if (_destroyed || IsDisposed)
			return true;
		if (_answeringClose)
			return false;
		_answeringClose = true;
		try {
			return await ConfirmCloseAsync(cancellationToken);
		} finally {
			_answeringClose = false;
		}
	}
}
