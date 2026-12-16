// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Data;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>The drop-down items and the Save As command that the object text Copy button and its tool strip form share.</summary>
internal static class ObjectTextCopyCommands {

	/// <summary>Creates a "Copy As" item for each format, tagged with its format, ticked when chosen and handled by <paramref name="click"/>.</summary>
	public static ToolStripMenuItem[] CreateFormatItems(EventHandler click) {
		// Each item names its format as the formatter's file filters do, and its tick shows the format in use.
		return Enum.GetValues<ObjectTextFormat>().Select(format => {
			var item = new ToolStripMenuItem { Name = $"_copyAs{format}MenuItem", Text = $"Copy as {Tools.Enums.GetDisplayText(format)}", Tag = format, CheckOnClick = true };
			item.Click += click;
			return item;
		}).ToArray();
	}

	/// <summary>Ticks the format item of <paramref name="format"/> and enables every item only while there is something to copy.</summary>
	public static void UpdateItems(ToolStripItemCollection items, ObjectTextFormat format, bool enabled) {
		// Only the format items are ticked; other items are left as their owner set them.
		foreach (var item in items.OfType<ToolStripMenuItem>()) {
			item.Enabled = enabled;
			if (item.Tag is ObjectTextFormat itemFormat)
				item.Checked = itemFormat == format;
		}
	}

	/// <summary>Asks for a file, starting with <paramref name="format"/>, and writes the text for the chosen file type to it.</summary>
	/// <returns>The format of the file written, or null when the user cancelled.</returns>
	public static async Task<ObjectTextFormat?> SaveAsAsync(IWin32Window owner, string title, ObjectTextFormat format, Func<ObjectTextFormat, Task<string>> createTextAsync) {
		// The dialog offers every format and names the file after the title.
		var formats = Enum.GetValues<ObjectTextFormat>();
		using var picker = new SaveFileDialog {
			Title = "Save As",
			FileName = string.Concat((string.IsNullOrWhiteSpace(title) ? "Object" : title).Select(character => Path.GetInvalidFileNameChars().Contains(character) ? '_' : character)),
			Filter = string.Join("|", formats.Select(ObjectTextFormatter.GetFileFilter)),
			FilterIndex = Array.IndexOf(formats, format) + 1,
			AddExtension = true,
			OverwritePrompt = true,
			RestoreDirectory = true
		};
		if (picker.ShowDialog(owner) != DialogResult.OK)
			return null;

		// The chosen file type decides the format written.
		var chosen = formats[picker.FilterIndex - 1];
		var path = picker.FileName;
		var text = await createTextAsync(chosen);

		// Creating the file can wait on a network share or a virus scanner, so it is written on a worker.
		await Task.Run(() => File.WriteAllTextAsync(path, text, new UTF8Encoding(true)));
		return chosen;
	}
}
