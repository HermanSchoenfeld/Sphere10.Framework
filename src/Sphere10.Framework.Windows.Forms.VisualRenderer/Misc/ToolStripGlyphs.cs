// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// Gives the commands of a tool strip their icons from the symbol font that Windows installs, Segoe MDL2 Assets, drawn at the size the
/// tool strip needs for its DPI. The library therefore ships no icon files.
/// </summary>
internal static class ToolStripGlyphs {

	/// <summary>A printer.</summary>
	public const char Print = '\uE749';

	/// <summary>A disk, for writing a file.</summary>
	public const char Save = '\uE74E';

	/// <summary>A magnifier with a plus.</summary>
	public const char ZoomIn = '\uE8A3';

	/// <summary>A magnifier with a minus.</summary>
	public const char ZoomOut = '\uE71F';

	/// <summary>A magnifier, for the actual size.</summary>
	public const char ActualSize = '\uE71E';

	/// <summary>A plus, for inserting.</summary>
	public const char Insert = '\uE710';

	/// <summary>An arrow that turns back.</summary>
	public const char Undo = '\uE7A7';

	/// <summary>An arrow that turns forward.</summary>
	public const char Redo = '\uE7A6';

	/// <summary>Two arrows in a circle.</summary>
	public const char Refresh = '\uE72C';

	/// <summary>A clock with an arrow that turns back, for returning to what was last saved.</summary>
	public const char Revert = '\uE81C';

	/// <summary>A page under a magnifier, for a print preview.</summary>
	public const char Preview = '\uE8FF';

	private const string SymbolFont = "Segoe MDL2 Assets";

	/// <summary>
	/// Draws a glyph as the image of a tool strip item, in the item's text colour, and disposes the image it replaces. Where the symbol
	/// font is not installed the item shows its text instead.
	/// </summary>
	/// <param name="item">The command.</param>
	/// <param name="glyph">One of the glyphs this class names.</param>
	/// <param name="pixelSize">The width and height of the image in device pixels, normally the tool strip's logical 16 at its DPI.</param>
	public static void Apply(ToolStripItem item, char glyph, int pixelSize) {
		// Without the symbol font the command is known by its text
		var image = Create(glyph, pixelSize, item.ForeColor);
		item.ReplaceImage(image);
		if (image == null)
			item.DisplayStyle = ToolStripItemDisplayStyle.Text;
	}

	/// <summary>Draws a glyph as an image the caller owns and disposes.</summary>
	/// <param name="glyph">One of the glyphs this class names.</param>
	/// <param name="pixelSize">The width and height of the image in device pixels.</param>
	/// <param name="color">The colour the glyph is drawn in, normally the text colour of the item that shows it.</param>
	/// <returns>The image, or null where the symbol font is not installed.</returns>
	public static Bitmap Create(char glyph, int pixelSize, Color color) {
		// GDI+ answers a request for a font that is not installed with another family, in which the glyph would be an empty box
		using var font = new Font(SymbolFont, pixelSize, FontStyle.Regular, GraphicsUnit.Pixel);
		if (!font.Name.Equals(SymbolFont, StringComparison.OrdinalIgnoreCase))
			return null;

		// The glyph fills its em square, so it is drawn at the size of the image and centred
		var image = new Bitmap(pixelSize, pixelSize, PixelFormat.Format32bppArgb);
		using var graphics = Graphics.FromImage(image);
		using var brush = new SolidBrush(color);
		using var format = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
		graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
		graphics.DrawString(glyph.ToString(), font, brush, new RectangleF(0, 0, pixelSize, pixelSize), format);
		return image;
	}
}
