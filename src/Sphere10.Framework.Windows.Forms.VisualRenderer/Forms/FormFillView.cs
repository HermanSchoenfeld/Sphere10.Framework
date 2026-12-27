// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// Shows a form of the forms library for a person to fill in and send, inside the application. The form is drawn as a page draws it,
/// with its checks, its files and its signature box. When the person sends it, what was entered goes to the host's
/// <see cref="IFormFillReceiver"/> and nowhere else: nothing leaves the machine. The receiver's answer goes back to the page, which
/// shows a refusal at its fields or the form's closing words, and an accepted form raises <see cref="Accepted"/>.
/// </summary>
/// <remarks>
/// The form is read from its text, as markup or JSON, each time it is shown. The settings are read on the worker thread that draws the
/// form, so a host sets them before it shows a form. The receiver is asked on a thread-pool thread.
/// </remarks>
public partial class FormFillView : UserControlEx {

	/// <summary>The path below the document that the form is sent to. The view answers a post to it and to no other path.</summary>
	public const string SubmitPath = "form-submit";

	private const string JsonContentType = "application/json; charset=utf-8";

	/// <summary>
	/// Raised after the receiver accepted a sending, with what was sent, on the thread of the control's window. A control without a
	/// window, whose page another view shows, raises it on the thread of the application's most recent open window, and only an
	/// application with no open window is told on the thread the receiver ran on. A host closes its window or shows the stored form
	/// from here. The streams of the request's files have been read by then.
	/// </summary>
	public event EventHandlerEx<FormSubmitRequest> Accepted;

	/// <summary>
	/// Raised when the receiver failed on a sending, with the failure, on the thread <see cref="Accepted"/> is raised on. The page is
	/// answered as by a server that failed and says that the form could not be sent, so this is where a host learns why.
	/// </summary>
	public event EventHandlerEx<Exception> SubmitFailed;

	/// <summary>Creates the control with an empty view.</summary>
	public FormFillView() => InitializeComponent();

	/// <summary>The view the form is shown in, for zooming and for what a host does to a shown page.</summary>
	[Browsable(false)]
	public VisualRendererView View => _form.View;

	/// <summary>How the form's markup is read, such as with the safe vocabulary. Null reads with <see cref="FormMarkupOptions.Full"/>.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public FormMarkupOptions MarkupOptions {
		get => _form.MarkupOptions;
		set => _form.MarkupOptions = value;
	}

	/// <summary>
	/// The themes and the mode the form is drawn with, or null for the renderer's defaults. The form is always drawn for an offline
	/// document, whatever environment and asset base address the options name.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public RenderOptions RenderOptions {
		get => _form.RenderOptions;
		set => _form.RenderOptions = value;
	}

	/// <summary>The catalog the themes are read from, or null for the themes of the started Sphere10 Framework.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ThemeCatalog Themes {
		get => _form.Themes;
		set => _form.Themes = value;
	}

	/// <summary>
	/// Binds the form and builds what the renderer draws. Null uses the preparer registered with the started Sphere10 Framework, which
	/// <c>AddFormServices</c> registers.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public FormPreparer Preparer {
		get => _form.Preparer;
		set => _form.Preparer = value;
	}

	/// <summary>Supplies the files the drawn form refers to by relative address, such as its images, or null when it refers to none.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public IVisualResourceProvider Resources {
		get => _form.Resources;
		set => _form.Resources = value;
	}

	/// <summary>Draws a form to fill in on a worker thread, shows it and completes when the engine has loaded it.</summary>
	/// <param name="formText">The form as markup or JSON.</param>
	/// <param name="values">What the form holds when it is shown, by the identifier of each field, such as what the host knows already. Null shows the form's own defaults.</param>
	/// <param name="receiver">Takes what the person sends.</param>
	/// <param name="options">
	/// What the host tells the form's drawing, such as the address of a named source. Its <see cref="FormViewOptions.Action"/> is replaced:
	/// the form is sent to this control. Null tells it nothing more.
	/// </param>
	/// <param name="cancellationToken">Ends the wait.</param>
	/// <exception cref="InvalidOperationException">The text cannot be read as a form. The message lists its problems.</exception>
	/// <exception cref="VisualRendererEngineException">The engine is missing or could not start, or the page could not be loaded.</exception>
	public async Task ShowAsync(string formText, FormValues values, IFormFillReceiver receiver, FormViewOptions options = null, CancellationToken cancellationToken = default) {
		var document = await Task.Run(() => RenderAsync(formText, values, receiver, options, cancellationToken), cancellationToken);
		await _form.View.ShowAsync(document, cancellationToken);
	}

	/// <summary>
	/// Draws a form to fill in as a document whose posts go to a receiver, for a host that shows it in a view of its own. It reads the
	/// control's settings and none of its controls, so a host may call it on a worker thread.
	/// </summary>
	/// <param name="formText">The form as markup or JSON.</param>
	/// <param name="values">What the form holds when it is shown, by the identifier of each field. Null draws the form's own defaults.</param>
	/// <param name="receiver">Takes what the person sends.</param>
	/// <param name="options">What the host tells the form's drawing. Its <see cref="FormViewOptions.Action"/> is replaced. Null tells it nothing more.</param>
	/// <param name="cancellationToken">Ends the drawing.</param>
	/// <exception cref="InvalidOperationException">The text cannot be read as a form. The message lists its problems.</exception>
	public async Task<VisualRendererDocument> RenderAsync(string formText, FormValues values, IFormFillReceiver receiver, FormViewOptions options = null, CancellationToken cancellationToken = default) {
		// The form is sent to this control, whatever address the host's options name, and nothing in it was entered before this moment
		Guard.ArgumentNotNull(receiver, nameof(receiver));
		var drawnUtc = DateTime.UtcNow;
		var document = await _form.RenderAsync(formText, values, FormMode.Edit, (options ?? new FormViewOptions()) with { Action = SubmitPath }, null, cancellationToken);
		var formName = FormInspector.Inspect(formText, MarkupOptions).Form.Name;
		return document.WithPostReceiver(new PostReceiver(this, receiver, formName, drawnUtc));
	}

	/// <summary>Calls <see cref="OnAccepted"/> and then raises <see cref="Accepted"/>.</summary>
	/// <param name="request">What was sent and accepted.</param>
	protected void NotifyAccepted(FormSubmitRequest request) {
		// The hook runs before the observers
		OnAccepted(request);
		Accepted?.Invoke(request);
	}

	/// <summary>Lets a derived control react to an accepted sending before the observers.</summary>
	/// <param name="request">What was sent and accepted.</param>
	protected virtual void OnAccepted(FormSubmitRequest request) {
	}

	/// <summary>Calls <see cref="OnSubmitFailed"/> and then raises <see cref="SubmitFailed"/>.</summary>
	/// <param name="error">What the receiver failed with.</param>
	protected void NotifySubmitFailed(Exception error) {
		// The hook runs before the observers
		OnSubmitFailed(error);
		SubmitFailed?.Invoke(error);
	}

	/// <summary>Lets a derived control react to a receiver that failed before the observers.</summary>
	/// <param name="error">What the receiver failed with.</param>
	protected virtual void OnSubmitFailed(Exception error) {
	}

	// Tells the host on the thread of the application's windows, unless the control has gone meanwhile. A control without a window,
	// whose page another view shows, is told through the most recent open window. An application with no open window has no such
	// thread, and its host is told where the receiver ran.
	private void TellHost(Action tell) {
		if (IsDisposed || Disposing)
			return;

		// Already there: the thread of the control's window, or a thread of windows for a control that has none
		if (IsHandleCreated ? !InvokeRequired : SynchronizationContext.Current is System.Windows.Forms.WindowsFormsSynchronizationContext) {
			tell();
			return;
		}
		try {
			this.BeginInvokeEx(() => {
				if (!IsDisposed && !Disposing)
					tell();
			});
		} catch (InvalidOperationException) {
			// No window is open, or the control's own went between the question and the call
			if (!IsDisposed && !Disposing)
				tell();
		}
	}

	// The answer the forms script of the page reads.
	private static VisualRendererResponse ToResponse(FormFillReply reply) {
		using var stream = new MemoryStream();
		using (var json = new Utf8JsonWriter(stream)) {
			json.WriteStartObject();
			json.WriteBoolean("accepted", reply.IsAccepted);
			if (!reply.IsAccepted) {
				json.WriteStartArray("errors");
				foreach (var error in reply.Errors ?? Array.Empty<FormFieldMessage>()) {
					json.WriteStartObject();
					json.WriteString("field", error.Field);
					json.WriteString("message", error.Message);
					json.WriteEndObject();
				}
				json.WriteEndArray();
			}
			if (!string.IsNullOrEmpty(reply.Message))
				json.WriteString("message", reply.Message);
			json.WriteEndObject();
		}
		return new VisualRendererResponse(200, "OK", JsonContentType, stream.ToArray());
	}

	#region Inner Types

	// Takes the post of one drawn form: reads it, asks the host's receiver and answers the page.
	private sealed class PostReceiver : IVisualPostReceiver {
		private readonly FormFillView _view;
		private readonly IFormFillReceiver _receiver;
		private readonly string _formName;
		private readonly DateTime _drawnUtc;

		public PostReceiver(FormFillView view, IFormFillReceiver receiver, string formName, DateTime drawnUtc) {
			_view = view;
			_receiver = receiver;
			_formName = formName;
			_drawnUtc = drawnUtc;
		}

		public async Task<VisualRendererResponse> ReceiveAsync(VisualRendererPost post, CancellationToken cancellationToken) {
			// Only the form's own address is taken, and only what the forms script posts
			if (post.RelativePath != SubmitPath)
				return null;
			if (!FormPostReader.TryRead(post, out var request))
				return new VisualRendererResponse(400, "Bad Request", null, default);
			request.FormName = _formName;
			request.DrawnUtc = _drawnUtc;
			FormFillReply reply;
			try {
				reply = await _receiver.SubmitAsync(request, cancellationToken) ?? throw new InvalidOperationException("The receiver of the form gave no answer.");
			} catch (Exception error) when (error is not OperationCanceledException) {
				// The page is answered as by a server that failed, and the host is told why
				_view.TellHost(() => _view.NotifySubmitFailed(error));
				throw;
			}
			if (reply.IsAccepted)
				_view.TellHost(() => _view.NotifyAccepted(request));
			return ToResponse(reply);
		}
	}

	#endregion
}
