// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The checks of a file field: a value is the key, a GUID, that the receiver stored the file under.</summary>
public sealed class FileFieldChecker : FieldCheckerBase<FileField> {

	/// <inheritdoc />
	public override bool IsWellFormed(FileField field, string value) => Guid.TryParse(value, out _);

	/// <inheritdoc />
	public override string GetInvalidMessage(FileField field, FormMessages messages) => messages.InvalidFile;

	/// <summary>The kinds of file a field accepts: its own list, else images for a photo and videos for a video, else any file (null).</summary>
	/// <param name="field">The field.</param>
	public static string GetAccept(FileField field)
		=> !string.IsNullOrEmpty(field.Accept) ? field.Accept : field switch {
			PhotoBox => "image/*",
			VideoBox => "video/*",
			_ => null
		};
}