// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>Draws the green start triangle, the red stop square and the pause bars shared by the start/stop buttons.</summary>
internal static class StartStopGlyph {
	public static readonly Color StartColor = Color.FromArgb(46, 160, 67);
	public static readonly Color StopColor = Color.FromArgb(209, 52, 56);
	public static readonly Color PauseColor = Color.FromArgb(59, 65, 73);

	// Each pause bar's share of the glyph's width; the rest is the gap between the two.
	private const float PauseBarShare = 0.36f;

	/// <summary>Creates a caller-owned square image of what the next click requests: the start triangle while the operation is stopped; while
	/// it runs, the stop square, or the pause bars of an operation that its button pauses.</summary>
	public static Bitmap Create(bool running, bool pauses, int size) {
		Guard.ArgumentInRange(size, 8, 256, nameof(size));
		var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
		using var graphics = Graphics.FromImage(bitmap);
		using var brush = new SolidBrush(!running ? StartColor : pauses ? PauseColor : StopColor);
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.PixelOffsetMode = PixelOffsetMode.Half;
		var inset = size * 0.19f;
		var side = size - 2 * inset;
		if (!running)
			graphics.FillPolygon(brush, new[] { new PointF(inset + size * 0.05f, inset - size * 0.03f), new PointF(size - inset + size * 0.03f, size / 2f),
				new PointF(inset + size * 0.05f, size - inset + size * 0.03f) });
		else if (pauses) {
			var bar = side * PauseBarShare;
			graphics.FillRectangle(brush, inset, inset, bar, side);
			graphics.FillRectangle(brush, size - inset - bar, inset, bar, side);
		} else
			graphics.FillRectangle(brush, inset, inset, side, side);
		return bitmap;
	}
}
