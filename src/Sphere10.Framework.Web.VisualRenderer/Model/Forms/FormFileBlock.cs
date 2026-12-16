// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// A photo, video or attachment field of a form. The file a visitor chooses is posted with the submission, and the accepted types and
/// the size limit are among its <see cref="FormFieldBlock.Rules"/>.
/// </summary>
public sealed record FormFileBlock : FormFieldBlock {
	/// <summary>What the field takes.</summary>
	public FormFileKind Kind { get; init; }

	/// <summary>The media types and file name endings the file chooser offers, such as <c>image/*</c>, or null for any file.</summary>
	public string Accept { get; init; }

	/// <summary>The address of the stored file, which a form drawn as answers links to, or null.</summary>
	public string FileUrl { get; init; }

	/// <summary>The name of the stored file, which a form drawn as answers shows.</summary>
	public string FileName { get; init; }
}
