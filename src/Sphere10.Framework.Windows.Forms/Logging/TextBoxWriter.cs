// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>
/// Appends written text to a text box on its UI thread, from any thread. Text written after the text box is disposed is dropped, so a logger
/// that outlives its screen, such as an asynchronous one still draining its queue, writes nowhere instead of failing.
/// </summary>
public class TextBoxWriter : SyncTextWriter {
	private readonly TextBox _textBox;

	public TextBoxWriter(TextBox textBox) {
		_textBox = textBox;
	}

	/// <summary>Appends <paramref name="value"/> to the text box on its UI thread, or drops it when the text box is disposed.</summary>
	protected override void InternalWrite(string value) {
		// A disposed text box takes no more text, and the append checks again because disposal can happen while it is dispatched
		if (_textBox.IsDisposed)
			return;
		_textBox.InvokeEx(() => {
			if (!_textBox.IsDisposed)
				_textBox.AppendText(value);
		});
	}
}
