// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Data;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>
/// A Copy button for an object: its main part copies <see cref="Source"/> to the clipboard in the ticked <see cref="Format"/>, and its
/// drop-down copies it as Text, Markdown, JSON, XML or CSV, or saves it to a file in any of them.
/// </summary>
/// <remarks>
/// The text comes from <see cref="Formatter"/>, an <see cref="ObjectTextFormatter"/>, so every Copy button of an application writes
/// an object the same way its exports do. Choosing a format from the drop-down ticks it, and the main part copies in that format
/// until another is chosen. The drop-down opens from its arrow, a right-click, the Down key or the Applications key. The button owns
/// its menu and disposes it, and shows a failure to copy or save in a dialog.
/// </remarks>
public class ObjectTextCopyButton : SplitButton {
	private const string DefaultText = "&Copy";
	private readonly ContextMenuStrip _formatMenu;
	private readonly ToolStripMenuItem _saveMenuItem;

	/// <summary>Creates the button with a drop-down item for each format and a Save As command.</summary>
	public ObjectTextCopyButton() {
		// Each format copies in that format and becomes the ticked one.
		AutoSize = false;
		Text = DefaultText;
		_formatMenu = new ContextMenuStrip { Name = "_formatMenu" };
		_formatMenu.Items.AddRange(ObjectTextCopyCommands.CreateFormatItems(FormatMenuItem_Click));

		// Saving follows the formats, below a separator.
		_saveMenuItem = new ToolStripMenuItem { Name = "_saveMenuItem", Text = "&Save As..." };
		_saveMenuItem.Click += SaveMenuItem_Click;
		_formatMenu.Items.Add(new ToolStripSeparator());
		_formatMenu.Items.Add(_saveMenuItem);
		_formatMenu.Opening += FormatMenu_Opening;
		base.SplitMenuStrip = _formatMenu;
	}

	/// <summary>Whether the button sizes itself to its text; a fixed size by default, like the dialog buttons beside it.</summary>
	[DefaultValue(false)]
	public override bool AutoSize {
		get => base.AutoSize;
		set => base.AutoSize = value;
	}

	/// <summary>The button's caption.</summary>
	[DefaultValue(DefaultText)]
	public override string Text {
		get => base.Text;
		set => base.Text = value;
	}

	/// <summary>The object to copy. The button copies nothing while it is null.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public object Source { get; set; }

	/// <summary>The heading of a Text or Markdown copy, the XML root's title and the suggested file name.</summary>
	[Category("Appearance")]
	[DefaultValue(null)]
	[Localizable(true)]
	public string Title { get; set; }

	/// <summary>The format the main part copies in, ticked in the drop-down.</summary>
	[Category("Behavior")]
	[DefaultValue(ObjectTextFormat.Text)]
	public ObjectTextFormat Format { get; set; } = ObjectTextFormat.Text;

	/// <summary>The formatter that writes <see cref="Source"/>; <see cref="ObjectTextFormatter.Current"/> when null.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ObjectTextFormatter Formatter { get; set; }

	/// <summary>The button supplies its own drop-down, which is not a designer component.</summary>
	[Browsable(false)]
	[EditorBrowsable(EditorBrowsableState.Never)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public new ContextMenuStrip SplitMenuStrip => base.SplitMenuStrip;

	/// <summary>The button supplies its own drop-down, which is not a designer component.</summary>
	[Browsable(false)]
	[EditorBrowsable(EditorBrowsableState.Never)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public override ContextMenuStrip ContextMenuStrip {
		get => base.ContextMenuStrip;
		set {
			// Only the button's own menu is accepted, which the designer and the base constructor assign.
			if (!ReferenceEquals(value, base.ContextMenuStrip))
				throw new NotSupportedException($"{nameof(ObjectTextCopyButton)} supplies its own drop-down.");
		}
	}

	/// <summary>The text the button copies or saves for a format.</summary>
	public string CreateText(ObjectTextFormat format) => (Formatter ?? ObjectTextFormatter.Current).Format(Source, format, Title);

	/// <summary>The text the button copies or saves for a format, written on a worker so that a large object does not hold the UI thread.</summary>
	public Task<string> CreateTextAsync(ObjectTextFormat format, CancellationToken cancellationToken = default) {
		// The source, title and formatter are read here, on the button's thread.
		var source = Source;
		var title = Title;
		var formatter = Formatter ?? ObjectTextFormatter.Current;
		return source == null ? Task.FromResult<string>(null) : Task.Run(() => formatter.Format(source, format, title), cancellationToken);
	}

	/// <summary>Copies <see cref="Source"/> to the clipboard in <see cref="Format"/>.</summary>
	public void Copy() {
		// The clipboard holds Unicode text, so every format pastes as written.
		if (Source != null)
			Clipboard.SetText(CreateText(Format), TextDataFormat.UnicodeText);
	}

	/// <summary>Copies <see cref="Source"/> to the clipboard in <see cref="Format"/>, as the main part does: the text is written on a worker and
	/// placed on the clipboard on the button's thread. Call it on that thread.</summary>
	public async Task CopyAsync(CancellationToken cancellationToken = default) {
		if (await CreateTextAsync(Format, cancellationToken) is { } text)
			Clipboard.SetText(text, TextDataFormat.UnicodeText);
	}

	/// <summary>Copies the source when the main part is clicked.</summary>
	protected override async void OnClick(EventArgs e) {
		// Subscribers run first, then a failure to copy is shown rather than thrown into the message loop.
		base.OnClick(e);
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => CopyAsync());
		if (error != null && !IsDisposed)
			await DialogEx.ShowAsync(FindForm(), SystemIconType.Error, "Copy", error.ToUserMessage(), "OK");
	}

	/// <summary>Releases the button's drop-down and its handlers.</summary>
	protected override void Dispose(bool disposing) {
		// The menu is the button's own, so it goes with the button.
		if (disposing) {
			foreach (var item in _formatMenu.Items.OfType<ToolStripMenuItem>().Where(item => item.Tag is ObjectTextFormat))
				item.Click -= FormatMenuItem_Click;
			_saveMenuItem.Click -= SaveMenuItem_Click;
			_formatMenu.Opening -= FormatMenu_Opening;
			_formatMenu.Dispose();
		}
		base.Dispose(disposing);
	}

	// Ticks the current format and offers nothing to copy or save without a source.
	private void FormatMenu_Opening(object sender, CancelEventArgs e) {
		// The Save As item has no format, so only the format items are ticked.
		ObjectTextCopyCommands.UpdateItems(_formatMenu.Items, Format, Source != null);
	}

	// Makes the chosen format the ticked one and copies in it.
	private void FormatMenuItem_Click(object sender, EventArgs e) {
		// The main part's click copies, so choosing a format behaves as clicking it in that format.
		Format = (ObjectTextFormat)((ToolStripItem)sender).Tag;
		OnClick(EventArgs.Empty);
	}

	// Saves the source to a file in the format the file type selects.
	private async void SaveMenuItem_Click(object sender, EventArgs e) {
		// The dialog offers every format, starting with the ticked one; the file type chosen becomes the ticked format, and a failure to
		// write is shown in a dialog.
		try {
			if (await ObjectTextCopyCommands.SaveAsAsync(FindForm(), Title, Format, format => CreateTextAsync(format)) is { } saved)
				Format = saved;
		} catch (Exception error) {
			if (!IsDisposed)
				await DialogEx.ShowAsync(FindForm(), SystemIconType.Error, "Save As", error.ToUserMessage(), "OK");
		}
	}
}
