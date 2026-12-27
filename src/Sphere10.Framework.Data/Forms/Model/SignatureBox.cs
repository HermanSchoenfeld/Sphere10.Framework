// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// A field the visitor signs by drawing in a box with a mouse, a finger or a pen. The page posts the drawing as a PNG file and, as the
/// field's value, the moment the drawing was finished. Once stored, the value is the key of the file, and the file's
/// <see cref="FormSubmissionFile.SignedUtc"/> holds the moment.
/// </summary>
/// <remarks>
/// A signature is always a PNG image, so the field takes no <see cref="FileField.Accept"/>. Its <see cref="FileField.MaxSize"/> is
/// <see cref="DefaultMaxSize"/> unless it says otherwise, and its <see cref="Field.Placeholder"/> is the hint drawn in the empty box. A
/// drawing is at most <see cref="MaxWidth"/> by <see cref="MaxHeight"/> pixels, which is room to spare for the box at twice the size the
/// screen shows it.
/// </remarks>
public sealed record SignatureBox : FileField {

	/// <summary>The largest signature accepted when the field sets no limit of its own.</summary>
	public const string DefaultMaxSize = "256KB";

	/// <summary>The widest drawing read, in pixels.</summary>
	public const int MaxWidth = 2048;

	/// <summary>The tallest drawing read, in pixels.</summary>
	public const int MaxHeight = 1024;

	/// <summary>The media type of a signature.</summary>
	public const string ContentType = "image/png";

	/// <summary>The name the page gives the file of a signature.</summary>
	public const string FileName = "signature.png";
}
