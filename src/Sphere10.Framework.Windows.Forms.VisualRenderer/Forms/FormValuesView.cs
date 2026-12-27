// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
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
/// Shows a form of the forms library with the values someone entered in it. By default the form is drawn as answers to read: each field
/// shows what was entered, a choice shows the text of its option, and nothing can be typed or sent. A product shows a filled-in form
/// with it, such as one a worker submitted. Given the files of the submission, a signature is shown as its drawing and any other file
/// as a link.
/// </summary>
/// <remarks>
/// The form is read from its text, as markup or JSON, each time it is shown, so a product that keeps the text a form was filled in under
/// shows the answers under the questions that were asked. The settings are read on the worker thread that draws the form, so a host sets
/// them before it shows a form.
/// </remarks>
public partial class FormValuesView : UserControlEx {

	/// <summary>Creates the control with an empty view.</summary>
	public FormValuesView() => InitializeComponent();

	/// <summary>The view the form is shown in, for printing, saving and zooming what is shown.</summary>
	[Browsable(false)]
	public VisualRendererView View => _view;

	/// <summary>How the form's markup is read, such as with the safe vocabulary. Null reads with <see cref="FormMarkupOptions.Full"/>.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public FormMarkupOptions MarkupOptions { get; set; }

	/// <summary>
	/// The themes and the mode the form is drawn with, or null for the renderer's defaults. The form is always drawn for an offline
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

	/// <summary>Supplies the files the drawn form refers to by relative address, such as its images, or null when it refers to none.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public IVisualResourceProvider Resources { get; set; }

	/// <summary>Draws a form with values on a worker thread, shows it and completes when the engine has loaded it.</summary>
	/// <param name="formText">The form as markup or JSON.</param>
	/// <param name="values">What was entered, by the identifier of each field. Null shows the form without values.</param>
	/// <param name="mode"><see cref="FormMode.View"/> shows answers to read. <see cref="FormMode.Edit"/> shows the form to change, holding the values.</param>
	/// <param name="cancellationToken">Ends the wait.</param>
	/// <exception cref="InvalidOperationException">The text cannot be read as a form. The message lists its problems.</exception>
	/// <exception cref="VisualRendererEngineException">The engine is missing or could not start, or the page could not be loaded.</exception>
	public Task ShowAsync(string formText, FormValues values, FormMode mode = FormMode.View, CancellationToken cancellationToken = default)
		=> ShowAsync(formText, values, mode, null, null, cancellationToken);

	/// <summary>
	/// Draws a form with values and the files of its submission on a worker thread, shows it and completes when the engine has loaded it.
	/// </summary>
	/// <param name="formText">The form as markup or JSON.</param>
	/// <param name="values">What was entered, by the identifier of each field. The value of a file field is the key of its stored file.</param>
	/// <param name="mode"><see cref="FormMode.View"/> shows answers to read. <see cref="FormMode.Edit"/> shows the form to change, holding the values.</param>
	/// <param name="options">
	/// What the host tells the form's drawing: <see cref="FormViewOptions.Files"/> names the stored files, and
	/// <see cref="FormViewOptions.FileUrl"/> the relative address each is served at. Null draws a file field as words alone.
	/// </param>
	/// <param name="files">Serves the stored files at those addresses, before <see cref="Resources"/> is asked. Null serves none.</param>
	/// <param name="cancellationToken">Ends the wait.</param>
	/// <exception cref="InvalidOperationException">The text cannot be read as a form. The message lists its problems.</exception>
	/// <exception cref="VisualRendererEngineException">The engine is missing or could not start, or the page could not be loaded.</exception>
	public async Task ShowAsync(string formText, FormValues values, FormMode mode, FormViewOptions options, IVisualResourceProvider files = null, CancellationToken cancellationToken = default) {
		var document = await Task.Run(() => RenderAsync(formText, values, mode, options, files, cancellationToken), cancellationToken);
		await _view.ShowAsync(document, cancellationToken);
	}

	/// <summary>
	/// Draws a form with values as a document, for a host that prints it or shows it elsewhere. It reads the control's settings and none of
	/// its controls, so a host may call it on a worker thread.
	/// </summary>
	/// <param name="formText">The form as markup or JSON.</param>
	/// <param name="values">What was entered, by the identifier of each field. Null draws the form without values.</param>
	/// <param name="mode"><see cref="FormMode.View"/> draws answers to read. <see cref="FormMode.Edit"/> draws the form to change, holding the values.</param>
	/// <param name="cancellationToken">Ends the drawing.</param>
	/// <exception cref="InvalidOperationException">The text cannot be read as a form. The message lists its problems.</exception>
	public Task<VisualRendererDocument> RenderAsync(string formText, FormValues values, FormMode mode = FormMode.View, CancellationToken cancellationToken = default)
		=> RenderAsync(formText, values, mode, null, null, cancellationToken);

	/// <summary>
	/// Draws a form with values and the files of its submission as a document, for a host that prints it or shows it elsewhere. It reads the
	/// control's settings and none of its controls, so a host may call it on a worker thread.
	/// </summary>
	/// <param name="formText">The form as markup or JSON.</param>
	/// <param name="values">What was entered, by the identifier of each field. The value of a file field is the key of its stored file.</param>
	/// <param name="mode"><see cref="FormMode.View"/> draws answers to read. <see cref="FormMode.Edit"/> draws the form to change, holding the values.</param>
	/// <param name="options">
	/// What the host tells the form's drawing: <see cref="FormViewOptions.Files"/> names the stored files, and
	/// <see cref="FormViewOptions.FileUrl"/> the relative address each is served at. Null draws a file field as words alone.
	/// </param>
	/// <param name="files">
	/// Serves the stored files at those addresses. The document asks it first and <see cref="Resources"/> for whatever it does not have, on
	/// the thread-pool thread that answers the browser. Null serves none.
	/// </param>
	/// <param name="cancellationToken">Ends the drawing.</param>
	/// <exception cref="InvalidOperationException">The text cannot be read as a form. The message lists its problems.</exception>
	public async Task<VisualRendererDocument> RenderAsync(string formText, FormValues values, FormMode mode, FormViewOptions options, IVisualResourceProvider files = null, CancellationToken cancellationToken = default) {
		// A form that was stored once may no longer read, such as after its vocabulary was narrowed
		var inspection = FormInspector.Inspect(formText ?? string.Empty, MarkupOptions);
		if (inspection.Form == null || inspection.HasErrors)
			throw new InvalidOperationException(
				$"The form cannot be shown.{Environment.NewLine}{string.Join(Environment.NewLine, inspection.Problems.Where(problem => problem.Severity == LogLevel.Error).Select(Describe))}"
			);

		// The form is bound to the values and drawn on a page that holds nothing else
		var preparer = Preparer ?? (Sphere10Framework.Instance.IsStarted ? Sphere10Framework.Instance.ServiceProvider.GetService<FormPreparer>() : null);
		Guard.Ensure(preparer != null, "No form preparer is available. Register the forms services with AddFormServices, or set the control's Preparer.");
		var form = inspection.Form;
		var context = new FormBindContext { Values = values == null ? new FormValues() : new FormValues(values), Mode = mode };
		var view = await preparer.PrepareAsync(form, context, options ?? new FormViewOptions(), cancellationToken);
		var page = new Page {
			Title = form.Title ?? form.Name ?? string.Empty,
			ShowTitle = false,
			Children = [new Html { Markup = "<style>body { padding: 1rem; }</style>" }, view]
		};
		var resources = files == null ? Resources : Resources == null ? files : new FilesThenResources(files, Resources);
		return VisualRendererDocument.Render(page, RenderOptions, Themes, resources);
	}

	// A problem with its place, when it has one.
	private static string Describe(FormProblem problem)
		=> problem.Line > 0 ? $"Line {problem.Line}, column {problem.Column}: {problem.Message}" : problem.Message;

	// The files of one form, and the control's resources for whatever those do not have.
	private sealed class FilesThenResources : IVisualResourceProvider {
		private readonly IVisualResourceProvider _files;
		private readonly IVisualResourceProvider _resources;

		public FilesThenResources(IVisualResourceProvider files, IVisualResourceProvider resources) {
			_files = files;
			_resources = resources;
		}

		public bool TryGetResource(string relativePath, out ReadOnlyMemory<byte> content)
			=> _files.TryGetResource(relativePath, out content) || _resources.TryGetResource(relativePath, out content);
	}
}
