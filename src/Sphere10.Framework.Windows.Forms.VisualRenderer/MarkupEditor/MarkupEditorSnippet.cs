// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>A piece of text a host offers for insertion, which a markup editor lists by name in the Insert menu of its tool strip.</summary>
/// <param name="Name">The name the menu shows, such as the element or the tag the text holds.</param>
/// <param name="Text">
/// The text that replaces the selection, written as it stands at the start of a line. A text of several lines breaks them with any line
/// break, and <see cref="LayOutAt"/> indents them as the line it is inserted on.
/// </param>
public sealed record MarkupEditorSnippet(string Name, string Text) {

	/// <summary>
	/// The symbol a menu shows beside the name: a character of Segoe MDL2 Assets, the symbol font Windows installs, such as
	/// <c>'\uE787'</c> for a calendar. A snippet without one has the null character, and its menu item shows no image.
	/// </summary>
	public char Symbol { get; init; }

	/// <summary>
	/// The text that puts the snippet into markup at a caret, laid out as the text around it. The lines after the snippet's first are
	/// indented as the caret's line is. An element, which is a snippet that begins with an angle bracket, inserted before the first text of
	/// a line takes a line of its own above that text, at the line's indent. A snippet put anywhere else begins exactly where the caret
	/// stands.
	/// </summary>
	/// <param name="markup">The text the snippet is inserted into.</param>
	/// <param name="caretLine">The caret's line, counted from 1. A line outside the text is taken as the nearest line of it.</param>
	/// <param name="caretColumn">The caret's column, counted from 1, where a tab is one column. A column outside the line is taken as the nearest of it.</param>
	/// <returns>The text to insert at the caret, with line feeds.</returns>
	public string LayOutAt(string markup, int caretLine, int caretColumn) {
		// The caret's line is split where the caret stands
		Guard.ArgumentNotNull(markup, nameof(markup));
		var lines = markup.ReplaceLineEndings("\n").Split('\n');
		var line = lines[Math.Clamp(caretLine - 1, 0, lines.Length - 1)];
		var column = Math.Clamp(caretColumn - 1, 0, line.Length);
		var before = line.Substring(0, column);
		var after = line.Substring(column);
		var text = (Text ?? string.Empty).ReplaceLineEndings("\n");

		// An element before the first text of its line: the caret stands in the line's indent, and the line's text moves down
		var afterIndent = after.Substring(0, after.Length - after.TrimStart(' ', '\t').Length);
		if (before.Trim(' ', '\t').Length == 0 && after.Length > afterIndent.Length && text.StartsWith('<'))
			return afterIndent + text.Replace("\n", "\n" + before + afterIndent) + "\n" + before;

		// Anywhere else the snippet begins at the caret, and its further lines begin where the caret's line does
		var indent = before.Substring(0, before.Length - before.TrimStart(' ', '\t').Length);
		return text.Replace("\n", "\n" + indent);
	}
}
