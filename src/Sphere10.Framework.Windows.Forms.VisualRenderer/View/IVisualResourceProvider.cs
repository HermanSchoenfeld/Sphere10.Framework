// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// Supplies the files a shown document refers to by relative URL and that its render result does not hold, such as the images of a page.
/// A host implements it over wherever those files are kept and passes it with the document.
/// </summary>
/// <remarks>
/// A <see cref="VisualRendererView"/> asks on a thread-pool thread, so that a slow read never holds the user interface, and may ask for
/// several files at once. An implementation therefore reads nothing that belongs to the UI thread and is safe to call from several threads.
/// </remarks>
public interface IVisualResourceProvider {

	/// <summary>Reads the file at a relative path.</summary>
	/// <param name="relativePath">
	/// The path below the document, with forward slashes and no leading slash, such as <c>images/logo.png</c>. It is already unescaped and
	/// never holds a <c>.</c> or <c>..</c> segment, a backslash or a colon.
	/// </param>
	/// <param name="content">The bytes of the file. The browser is told the content type of the path's extension.</param>
	/// <returns>False when there is no such file, which the browser receives as not found.</returns>
	bool TryGetResource(string relativePath, out ReadOnlyMemory<byte> content);
}
