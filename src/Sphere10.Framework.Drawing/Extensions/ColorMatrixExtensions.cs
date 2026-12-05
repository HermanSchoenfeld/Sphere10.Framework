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
using System.Runtime.Versioning;
using Sphere10.Framework.Drawing;

namespace Sphere10.Framework;

[SupportedOSPlatform("windows6.1")]
public static class ColorMatrixExtensions {
	public static ColorMatrix Clone(this ColorMatrix matrix) {
		Guard.ArgumentNotNull(matrix, nameof(matrix));
		var clone = new ColorMatrix();
		matrix.CopyTo(clone);
		return clone;
	}

	/// <summary>Copies every coefficient into an existing matrix; copying a matrix to itself is supported.</summary>
	public static void CopyTo(this ColorMatrix matrix, ColorMatrix destination) {
		Guard.ArgumentNotNull(matrix, nameof(matrix));
		Guard.ArgumentNotNull(destination, nameof(destination));
		for (var row = 0; row < ColorMatrices.Size; row++)
			for (var column = 0; column < ColorMatrices.Size; column++)
				destination.SetElement(row, column, matrix.GetElement(row, column));
	}

	/// <summary>Returns the matrix as a 5x5 array indexed [row, column].</summary>
	public static float[,] ToArray(this ColorMatrix matrix) {
		Guard.ArgumentNotNull(matrix, nameof(matrix));
		var values = new float[ColorMatrices.Size, ColorMatrices.Size];
		for (var row = 0; row < ColorMatrices.Size; row++)
			for (var column = 0; column < ColorMatrices.Size; column++)
				values[row, column] = matrix.GetElement(row, column);
		return values;
	}

	/// <summary>Returns the matrix as the jagged array layout used by GDI+ constructors.</summary>
	public static float[][] ToJaggedArray(this ColorMatrix matrix) {
		Guard.ArgumentNotNull(matrix, nameof(matrix));
		var values = new float[ColorMatrices.Size][];
		for (var row = 0; row < ColorMatrices.Size; row++) {
			values[row] = new float[ColorMatrices.Size];
			for (var column = 0; column < ColorMatrices.Size; column++)
				values[row][column] = matrix.GetElement(row, column);
		}
		return values;
	}

	/// <summary>Composes a transformation that applies this matrix first and <paramref name="next"/> afterwards.</summary>
	public static ColorMatrix Then(this ColorMatrix matrix, ColorMatrix next) => ColorMatrices.Multiply(matrix, next);

	/// <summary>Applies contrast around mid-gray and then a brightness offset after this matrix's own transformation.</summary>
	public static ColorMatrix WithBrightnessContrast(this ColorMatrix matrix, float brightness, float contrast)
		=> matrix.Then(ColorMatrices.CreateContrast(contrast)).Then(ColorMatrices.CreateBrightness(brightness));

	/// <summary>
	/// Transforms one colour as GDI+ and the Magnification API do: the colour is the row vector (R, G, B, A, 1) scaled to 0..1,
	/// multiplied by the matrix, and each channel of the result is clamped back to 0..255.
	/// </summary>
	public static Color Transform(this ColorMatrix matrix, Color color) {
		Guard.ArgumentNotNull(matrix, nameof(matrix));
		Span<float> input = stackalloc[] { color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f, 1f };
		Span<float> output = stackalloc float[4];
		for (var column = 0; column < 4; column++) {
			var sum = 0f;
			for (var row = 0; row < ColorMatrices.Size; row++)
				sum += input[row] * matrix.GetElement(row, column);
			output[column] = sum;
		}
		return Color.FromArgb(ToChannel(output[3]), ToChannel(output[0]), ToChannel(output[1]), ToChannel(output[2]));
	}

	/// <summary>Draws the image through the matrix into a new 32-bit ARGB bitmap of the same pixel size; the caller owns the result.</summary>
	public static Bitmap ApplyTo(this ColorMatrix matrix, Image image) {
		Guard.ArgumentNotNull(matrix, nameof(matrix));
		Guard.ArgumentNotNull(image, nameof(image));
		var result = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb);
		try {
			using var graphics = Graphics.FromImage(result);
			using var attributes = new ImageAttributes();
			attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
			graphics.DrawImage(image, new Rectangle(0, 0, image.Width, image.Height), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
			return result;
		} catch {
			result.Dispose();
			throw;
		}
	}

	public static bool IsIdentity(this ColorMatrix matrix, float tolerance = 0.00001f) => ColorMatrices.AreEqual(matrix, ColorMatrices.Identity, tolerance);

	public static bool ApproximatelyEquals(this ColorMatrix matrix, ColorMatrix other, float tolerance = 0.00001f) => ColorMatrices.AreEqual(matrix, other, tolerance);

	private static int ToChannel(float value) => (int)(Math.Clamp(value, 0f, 1f) * 255f + 0.5f);

	// System.Drawing 8 copies the whole matrix on every indexer access, while its named coefficients are plain fields; from .NET 9 the indexer
	// reads the coefficient in place.
	internal static float GetElement(this ColorMatrix matrix, int row, int column) {
#if NET9_0_OR_GREATER
		return matrix[row, column];
#else
		return (row * ColorMatrices.Size + column) switch {
			0 => matrix.Matrix00, 1 => matrix.Matrix01, 2 => matrix.Matrix02, 3 => matrix.Matrix03, 4 => matrix.Matrix04,
			5 => matrix.Matrix10, 6 => matrix.Matrix11, 7 => matrix.Matrix12, 8 => matrix.Matrix13, 9 => matrix.Matrix14,
			10 => matrix.Matrix20, 11 => matrix.Matrix21, 12 => matrix.Matrix22, 13 => matrix.Matrix23, 14 => matrix.Matrix24,
			15 => matrix.Matrix30, 16 => matrix.Matrix31, 17 => matrix.Matrix32, 18 => matrix.Matrix33, 19 => matrix.Matrix34,
			20 => matrix.Matrix40, 21 => matrix.Matrix41, 22 => matrix.Matrix42, 23 => matrix.Matrix43, 24 => matrix.Matrix44,
			_ => throw new ArgumentOutOfRangeException(nameof(column))
		};
#endif
	}

	internal static void SetElement(this ColorMatrix matrix, int row, int column, float value) {
#if NET9_0_OR_GREATER
		matrix[row, column] = value;
#else
		switch (row * ColorMatrices.Size + column) {
			case 0: matrix.Matrix00 = value; break;
			case 1: matrix.Matrix01 = value; break;
			case 2: matrix.Matrix02 = value; break;
			case 3: matrix.Matrix03 = value; break;
			case 4: matrix.Matrix04 = value; break;
			case 5: matrix.Matrix10 = value; break;
			case 6: matrix.Matrix11 = value; break;
			case 7: matrix.Matrix12 = value; break;
			case 8: matrix.Matrix13 = value; break;
			case 9: matrix.Matrix14 = value; break;
			case 10: matrix.Matrix20 = value; break;
			case 11: matrix.Matrix21 = value; break;
			case 12: matrix.Matrix22 = value; break;
			case 13: matrix.Matrix23 = value; break;
			case 14: matrix.Matrix24 = value; break;
			case 15: matrix.Matrix30 = value; break;
			case 16: matrix.Matrix31 = value; break;
			case 17: matrix.Matrix32 = value; break;
			case 18: matrix.Matrix33 = value; break;
			case 19: matrix.Matrix34 = value; break;
			case 20: matrix.Matrix40 = value; break;
			case 21: matrix.Matrix41 = value; break;
			case 22: matrix.Matrix42 = value; break;
			case 23: matrix.Matrix43 = value; break;
			case 24: matrix.Matrix44 = value; break;
			default: throw new ArgumentOutOfRangeException(nameof(column));
		}
#endif
	}
}
