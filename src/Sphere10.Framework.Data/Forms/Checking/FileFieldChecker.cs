// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Data.Forms;

/// <summary>The checks of a file field: a value is the key, a GUID, that the receiver stored the file under.</summary>
public sealed class FileFieldChecker : FieldCheckerBase<FileField> {

	/// <inheritdoc />
	public override bool IsWellFormed(FileField field, string value) => Guid.TryParse(value, out _);

	/// <inheritdoc />
	public override string GetInvalidMessage(FileField field, FormMessages messages) => messages.InvalidFile;

	/// <summary>
	/// The kinds of file a field accepts: its own list, else images for a photo and videos for a video, else any file (null). A signature
	/// has no list, because its drawing is read as a PNG image itself.
	/// </summary>
	/// <param name="field">The field.</param>
	public static string GetAccept(FileField field)
		=> field is SignatureBox ? null : !string.IsNullOrEmpty(field.Accept) ? field.Accept : field switch {
			PhotoBox => "image/*",
			VideoBox => "video/*",
			_ => null
		};

	/// <summary>The largest file a field accepts: its own limit, else <see cref="SignatureBox.DefaultMaxSize"/> for a signature, else none (null).</summary>
	/// <param name="field">The field.</param>
	public static string GetMaxSize(FileField field)
		=> !string.IsNullOrEmpty(field.MaxSize) ? field.MaxSize : field is SignatureBox ? SignatureBox.DefaultMaxSize : null;
}