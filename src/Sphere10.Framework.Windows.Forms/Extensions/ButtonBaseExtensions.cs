// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Drawing;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

public static class ButtonBaseExtensions {
	private static readonly Color DestructiveColor = Color.FromArgb(196, 43, 28);

	/// <summary>
	/// Replaces the button's 96-DPI image with one scaled to the button's DPI and disposes the original, which the button must own, as an image a
	/// designer loaded from resources is. Buttons do not scale their images, so on a scaled display they shrink against the button and its text.
	/// Call it once, after the designer sets the image.
	/// </summary>
	public static void ScaleImageToDeviceDpi(this ButtonBase button) {
		Guard.ArgumentNotNull(button, nameof(button));
		if (button.DeviceDpi == 96 || button.Image is not Bitmap original)
			return;
		// The scaling disposes the bitmap it is given, so it is given a copy: the button still shows the original until the scaled image replaces it.
		var scaled = new Bitmap(original);
		button.ScaleBitmapLogicalToDevice(ref scaled);
		button.Image = scaled;
		original.Dispose();
	}

	/// <summary>
	/// Draws the button red for an act that deletes, ends, stops, disables or discards something, or as the system draws it again. Only its
	/// colours change. A high contrast theme keeps the user's own button colours.
	/// </summary>
	internal static void SetDestructive(this ButtonBase button, bool isDestructive) {
		Guard.ArgumentNotNull(button, nameof(button));
		if (!isDestructive || SystemInformation.HighContrast) {
			button.FlatStyle = FlatStyle.Standard;
			button.ResetBackColor();
			button.ResetForeColor();
			button.UseVisualStyleBackColor = true;
			return;
		}
		button.UseVisualStyleBackColor = false;
		button.FlatStyle = FlatStyle.Flat;
		button.BackColor = DestructiveColor;
		button.ForeColor = Color.White;
		button.FlatAppearance.BorderColor = ControlPaint.Dark(DestructiveColor, 0.1f);
		button.FlatAppearance.MouseOverBackColor = ControlPaint.Light(DestructiveColor, 0.2f);
		button.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(DestructiveColor, 0.1f);
	}
}
