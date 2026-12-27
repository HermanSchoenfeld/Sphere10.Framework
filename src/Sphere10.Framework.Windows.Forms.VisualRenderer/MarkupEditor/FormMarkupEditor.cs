// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Application;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// A markup editor for a form of the forms library, written as markup or JSON. The text is read with <see cref="FormInspector.Inspect"/>,
/// whose problems are listed at their lines and columns, and a form without errors is prepared with <see cref="FormPreparer"/> and drawn
/// in the preview with the forms runtime, so that the author can fill it in and see its rules work.
/// </summary>
/// <remarks>
/// The previewed form has no address to send to, and the view lets no page leave its document, so what the author enters goes nowhere.
/// A form with errors is not drawn: the preview keeps the form it showed last. A product that previews with sample values or tokens, or
/// inside its own page layout, derives from the editor and overrides <see cref="CreateBindContext"/> or <see cref="CreatePage"/>. The
/// settings are read on the worker thread that builds the preview, so a host sets them before the editor is shown or between refreshes.
/// </remarks>
public class FormMarkupEditor : MarkupEditorBase {

	/// <summary>Creates an editor that offers <see cref="FormMarkupSnippets.All"/> for insertion. A host sets <see cref="MarkupEditorBase.Snippets"/> to offer others.</summary>
	public FormMarkupEditor() => Snippets = FormMarkupSnippets.All;

	/// <summary>How the form's markup is read, such as with the safe vocabulary. Null reads with <see cref="FormMarkupOptions.Full"/>.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public FormMarkupOptions MarkupOptions { get; set; }

	/// <summary>
	/// The themes and the mode the preview is drawn with, or null for the renderer's defaults. The preview is always drawn for an offline
	/// document, whatever environment and asset base address the options name.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public RenderOptions RenderOptions { get; set; }

	/// <summary>The catalog the themes are read from, or null for the themes of the started Sphere10 Framework.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ThemeCatalog Themes { get; set; }

	/// <summary>
	/// Binds the form and builds what the renderer draws. Null uses the preparer registered with the started Sphere10 Framework, which
	/// <c>AddFormServices</c> registers.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public FormPreparer Preparer { get; set; }

	/// <summary>Reads the text as a form and, when it has no errors, prepares the form and draws it on a page.</summary>
	/// <param name="text">The form as markup or JSON.</param>
	/// <param name="cancellationToken">Signalled when the editor is disposed or the refresh is cancelled.</param>
	protected override async Task<MarkupEditorPreview> BuildPreviewAsync(string text, CancellationToken cancellationToken) {
		// A form with errors cannot be bound, so the author fixes them before the preview follows
		var inspection = Inspect(text);
		Guard.Ensure(inspection != null, "The inspection step of a form editor returns an inspection.");
		var problems = inspection.Problems.Select(MarkupEditorProblem.From).ToArray();
		if (inspection.Form == null || inspection.HasErrors)
			return new MarkupEditorPreview(null, problems);

		// The form is drawn as an empty form to fill in, with no address to send it to
		var preparer = Preparer ?? (Sphere10Framework.Instance.IsStarted ? Sphere10Framework.Instance.ServiceProvider.GetService<FormPreparer>() : null);
		Guard.Ensure(preparer != null, "No form preparer is available. Register the forms services with AddFormServices, or set the editor's Preparer.");
		var view = await preparer.PrepareAsync(inspection.Form, CreateBindContext(inspection.Form), new FormViewOptions(), cancellationToken);
		return new MarkupEditorPreview(VisualRendererDocument.Render(CreatePage(inspection.Form, view), RenderOptions, Themes, Resources), problems);
	}

	/// <summary>
	/// Reads the text as a form and lists what is wrong with it. Here it is what <see cref="FormInspector.Inspect"/> finds. A product that
	/// stores forms overrides the step to inspect as it does when a form is saved, so that the author sees exactly what saving would
	/// refuse, including what the form names that the product does not have. A form with an error is not drawn.
	/// </summary>
	/// <remarks>The step runs on a worker thread and never touches the editor's controls.</remarks>
	/// <param name="text">The form as markup or JSON.</param>
	protected virtual FormInspection Inspect(string text) => FormInspector.Inspect(text, MarkupOptions);

	/// <summary>
	/// The values, the mode and the tokens the form is previewed with. Here it is an empty form to fill in. A product overrides the step to
	/// preview with sample values or with its own tokens.
	/// </summary>
	/// <remarks>The step runs on a worker thread and never touches the editor's controls.</remarks>
	/// <param name="form">The form that was read.</param>
	protected virtual FormBindContext CreateBindContext(Form form) => new();

	/// <summary>
	/// The page the form is drawn on. Here it is a page that holds nothing but the form, named after the form, with a margin around it,
	/// since a page that shows no title of its own draws its blocks from edge to edge. A product overrides the step to draw the form inside
	/// its own layout.
	/// </summary>
	/// <remarks>The step runs on a worker thread and never touches the editor's controls.</remarks>
	/// <param name="form">The form that was read.</param>
	/// <param name="view">The form as the preparer built it for drawing.</param>
	protected virtual PageBase CreatePage(Form form, FormView view)
		=> new Page {
			Title = form.Title ?? form.Name ?? string.Empty,
			ShowTitle = false,
			Children = [new Html { Markup = "<style>body { padding: 1rem; }</style>" }, view]
		};
}
