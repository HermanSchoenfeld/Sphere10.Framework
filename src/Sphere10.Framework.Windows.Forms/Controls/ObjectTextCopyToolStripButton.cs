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
/// The tool strip form of <see cref="ObjectTextCopyButton"/>: its button copies an object to the clipboard in the ticked <see cref="Format"/>,
/// and its drop-down copies it as Text, Flattened Text, Markdown, JSON, XML or CSV, or saves it to a file in any of them.
/// </summary>
/// <remarks>
/// The text comes from <see cref="Formatter"/>, an <see cref="ObjectTextFormatter"/>, so a screen's Copy writes an object as its exports and
/// inspections do. A screen whose object depends on its selection or on the format supplies it in <see cref="Copying"/>, which is raised
/// before each text is made; otherwise <see cref="Source"/> is copied. A screen may add its own items to the drop-down; the format items
/// come first. A failure to copy or save is shown in a dialog.
/// </remarks>
[ToolboxItem(false)]
public class ObjectTextCopyToolStripButton : ToolStripSplitButton {
	private readonly ToolStripMenuItem _saveMenuItem;

	/// <summary>Raised before a text is made, so that the owner can supply the object and title for the format being written.</summary>
	public event EventHandler<ObjectTextCopyingEventArgs> Copying;

	/// <summary>Creates the button with a drop-down item for each format and a Save As command.</summary>
	public ObjectTextCopyToolStripButton() {
		// Each format copies in that format and becomes the ticked one; saving follows below a separator.
		Text = "Copy";
		DropDownItems.AddRange(ObjectTextCopyCommands.CreateFormatItems(FormatMenuItem_Click));
		_saveMenuItem = new ToolStripMenuItem { Name = "_saveMenuItem", Text = "Save As..." };
		_saveMenuItem.Click += SaveMenuItem_Click;
		DropDownItems.Add(new ToolStripSeparator());
		DropDownItems.Add(_saveMenuItem);
	}

	/// <summary>The object to copy when <see cref="Copying"/> supplies none. The button copies nothing while neither gives one.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public object Source { get; set; }

	/// <summary>The heading of a Text or Markdown copy, the XML root's title and the suggested file name.</summary>
	[Category("Appearance")]
	[DefaultValue(null)]
	[Localizable(true)]
	public string Title { get; set; }

	/// <summary>The format the button copies in, ticked in the drop-down.</summary>
	[Category("Behavior")]
	[DefaultValue(ObjectTextFormat.Text)]
	public ObjectTextFormat Format { get; set; } = ObjectTextFormat.Text;

	/// <summary>The formatter that writes the object; <see cref="ObjectTextFormatter.Current"/> when null.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ObjectTextFormatter Formatter { get; set; }

	/// <summary>The Save As item of the drop-down, for an application to give its own icon.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ToolStripMenuItem SaveAsMenuItem => _saveMenuItem;

	/// <summary>The text the button copies or saves for a format, or null when there is nothing to copy.</summary>
	public string CreateText(ObjectTextFormat format) {
		// The owner supplies the object for this format, falling back to the button's own source and title.
		var request = new ObjectTextCopyingEventArgs(format, Source, Title);
		OnCopying(request);
		return request.Source == null ? null : (Formatter ?? ObjectTextFormatter.Current).Format(request.Source, format, request.Title);
	}

	/// <summary>The text the button copies or saves for a format, or null when there is nothing to copy. <see cref="Copying"/> is raised on the
	/// button's thread, where the owner reads its selection; the object is then written on a worker, so that a large one does not hold the UI
	/// thread. The object the owner supplies must not depend on controls.</summary>
	public async Task<string> CreateTextAsync(ObjectTextFormat format, CancellationToken cancellationToken = default) {
		// The owner supplies the object for this format, falling back to the button's own source and title.
		var request = new ObjectTextCopyingEventArgs(format, Source, Title);
		OnCopying(request);
		if (request.Source == null)
			return null;
		var formatter = Formatter ?? ObjectTextFormatter.Current;
		return await Task.Run(() => formatter.Format(request.Source, format, request.Title), cancellationToken);
	}

	/// <summary>Copies the object to the clipboard in <see cref="Format"/>.</summary>
	public void Copy() {
		// The clipboard holds Unicode text, so every format pastes as written.
		if (CreateText(Format) is { } text)
			Clipboard.SetText(text, TextDataFormat.UnicodeText);
	}

	/// <summary>Copies the object to the clipboard in <see cref="Format"/>, as the button does: the text is written on a worker and placed on the
	/// clipboard on the button's thread. Call it on that thread.</summary>
	public async Task CopyAsync(CancellationToken cancellationToken = default) {
		if (await CreateTextAsync(Format, cancellationToken) is { } text)
			Clipboard.SetText(text, TextDataFormat.UnicodeText);
	}

	/// <summary>Raises <see cref="Copying"/>.</summary>
	protected virtual void OnCopying(ObjectTextCopyingEventArgs args) => Copying?.Invoke(this, args);

	/// <summary>Copies when the button part is clicked.</summary>
	protected override async void OnButtonClick(EventArgs e) {
		// Subscribers run first, then a failure to copy is shown rather than thrown into the message loop.
		base.OnButtonClick(e);
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => CopyAsync());
		if (error != null)
			await DialogEx.ShowAsync(Owner?.FindForm(), SystemIconType.Error, "Copy", error.ToUserMessage(), "OK");
	}

	/// <summary>Ticks the current format before the drop-down opens.</summary>
	protected override void OnDropDownShow(EventArgs e) {
		// Items stay enabled: whether there is something to copy is the owner's to say when the text is made.
		ObjectTextCopyCommands.UpdateItems(DropDownItems, Format, Enabled);
		base.OnDropDownShow(e);
	}

	/// <summary>Releases the button's handlers.</summary>
	protected override void Dispose(bool disposing) {
		// The format items and Save As are the button's own.
		if (disposing) {
			foreach (var item in DropDownItems.OfType<ToolStripMenuItem>().Where(item => item.Tag is ObjectTextFormat))
				item.Click -= FormatMenuItem_Click;
			_saveMenuItem.Click -= SaveMenuItem_Click;
		}
		base.Dispose(disposing);
	}

	// Makes the chosen format the ticked one and copies in it.
	private void FormatMenuItem_Click(object sender, EventArgs e) {
		// Choosing a format behaves as clicking the button in that format.
		Format = (ObjectTextFormat)((ToolStripItem)sender).Tag;
		OnButtonClick(EventArgs.Empty);
	}

	// Saves the object to a file in the format the file type selects.
	private async void SaveMenuItem_Click(object sender, EventArgs e) {
		// The file type chosen becomes the ticked format, and a failure to write is shown in a dialog.
		var owner = Owner?.FindForm();
		try {
			if (await ObjectTextCopyCommands.SaveAsAsync(owner, CreateTitle(), Format, async format => await CreateTextAsync(format) ?? string.Empty) is { } saved)
				Format = saved;
		} catch (Exception error) {
			await DialogEx.ShowAsync(owner, SystemIconType.Error, "Save As", error.ToUserMessage(), "OK");
		}
	}

	// The title the owner gives the ticked format's text, for naming its file.
	private string CreateTitle() {
		// The owner may name the object differently from the button's own title.
		var request = new ObjectTextCopyingEventArgs(Format, Source, Title);
		OnCopying(request);
		return request.Title;
	}
}

/// <summary>The object and title an <see cref="ObjectTextCopyToolStripButton"/> is about to write in a format; its owner may replace both.</summary>
public sealed class ObjectTextCopyingEventArgs : EventArgs {
	/// <summary>Creates the request with the button's own object and title.</summary>
	public ObjectTextCopyingEventArgs(ObjectTextFormat format, object source, string title) {
		Format = format;
		Source = source;
		Title = title;
	}

	/// <summary>The format being written.</summary>
	public ObjectTextFormat Format { get; }

	/// <summary>The object to write; null writes nothing.</summary>
	public object Source { get; set; }

	/// <summary>The heading and file name of the text.</summary>
	public string Title { get; set; }
}
