// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Application;
using Sphere10.Framework.Web.VisualRenderer;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// A markup editor for a page of the visual renderer. The text is read with <see cref="VisualMarkup.Read"/>, whose problems are listed at
/// their lines and columns, and the page is drawn with <see cref="HtmlRenderer"/> in the preview as the author types.
/// </summary>
/// <remarks>
/// A page is previewed whenever the reader returns one, so the author sees the page without the parts that were left out and with their
/// problems listed. A product that fills the page with sample data, or checks rules of its own, derives from the editor and overrides
/// <see cref="PreparePageAsync"/>. The settings are read on the worker thread that builds the preview, so a host sets them before the
/// editor is shown or between refreshes.
/// </remarks>
public class PageMarkupEditor : MarkupEditorBase {

	/// <summary>How the markup is read, such as with a product's own tags or the safe vocabulary. Null reads with <see cref="VisualMarkupOptions.Full"/>.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public VisualMarkupOptions MarkupOptions { get; set; }

	/// <summary>
	/// The themes, the mode and the header and footer the preview is drawn with, or null for the renderer's defaults. The preview is always
	/// drawn for an offline document, whatever environment and asset base address the options name.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public RenderOptions RenderOptions { get; set; }

	/// <summary>The catalog the themes are read from, or null for the themes of the started Sphere10 Framework.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ThemeCatalog Themes { get; set; }

	/// <summary>
	/// Prepares the blocks of the page that need it before they are drawn, as a form does. Null uses the preparer registered with the
	/// started Sphere10 Framework, and prepares nothing when there is none.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public VisualPagePreparer PagePreparer { get; set; }

	/// <summary>What the preparers of the page's blocks read, such as the values and tokens of its forms. Null prepares with nothing.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public VisualPrepareContext PrepareContext { get; set; }

	/// <summary>Reads the text as a page, lets <see cref="PreparePageAsync"/> finish the page and draws it.</summary>
	/// <param name="text">The markup.</param>
	/// <param name="cancellationToken">Signalled when the editor is disposed or the refresh is cancelled.</param>
	protected override async Task<MarkupEditorPreview> BuildPreviewAsync(string text, CancellationToken cancellationToken) {
		// Text that cannot be read gives no page, only the place where its reader stopped
		var read = VisualMarkup.Read(text, MarkupOptions);
		var problems = read.Problems.Select(MarkupEditorProblem.From).ToList();
		if (read.Root is not PageBase page)
			return new MarkupEditorPreview(null, problems.ToArray());

		// The product has the last word on the page and may refuse to show it
		page = await PreparePageAsync(page, problems, cancellationToken);
		if (page == null)
			return new MarkupEditorPreview(null, problems.ToArray());
		return new MarkupEditorPreview(VisualRendererDocument.Render(page, RenderOptions, Themes, Resources), problems.ToArray());
	}

	/// <summary>
	/// Finishes the page that was read before it is drawn. Here the blocks that need preparing are prepared with <see cref="PagePreparer"/>.
	/// A product overrides the step to replace its tags with sample data, and adds to <paramref name="problems"/> what its own rules find.
	/// </summary>
	/// <remarks>The step runs on a worker thread and never touches the editor's controls.</remarks>
	/// <param name="page">The page as the markup's reader returned it.</param>
	/// <param name="problems">The problems of the text so far, which the step may add to.</param>
	/// <param name="cancellationToken">Signalled when the editor is disposed or the refresh is cancelled.</param>
	/// <returns>The page to draw, or null to keep the document the preview showed last.</returns>
	protected virtual async Task<PageBase> PreparePageAsync(PageBase page, IList<MarkupEditorProblem> problems, CancellationToken cancellationToken) {
		// A host that registered the forms services gets the forms of its pages drawn without setting anything
		var preparer = PagePreparer ?? (Sphere10Framework.Instance.IsStarted ? Sphere10Framework.Instance.ServiceProvider.GetService<VisualPagePreparer>() : null);
		return preparer == null ? page : await preparer.PrepareAsync(page, PrepareContext, cancellationToken);
	}
}
