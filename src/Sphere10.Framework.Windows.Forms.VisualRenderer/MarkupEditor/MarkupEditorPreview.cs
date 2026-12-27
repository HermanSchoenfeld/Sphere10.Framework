// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>What a markup editor's build step made of the text: the document to show and the problems to list.</summary>
/// <param name="Document">
/// The document that shows the text, or null when the text gives nothing to show. The editor then keeps the document it showed last
/// and says that the preview is not current.
/// </param>
/// <param name="Problems">The problems of the text, in the order of their places.</param>
public sealed record MarkupEditorPreview(VisualRendererDocument Document, MarkupEditorProblem[] Problems) {

	/// <summary>The problems of the text, in the order of their places. Never null.</summary>
	public MarkupEditorProblem[] Problems { get; init; } = Problems ?? Array.Empty<MarkupEditorProblem>();
}
