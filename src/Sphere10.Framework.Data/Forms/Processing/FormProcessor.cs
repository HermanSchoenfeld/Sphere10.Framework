// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Data;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// Accepts a submission of a stored form. It binds the submitted values, validates them, keeps the uploaded files, records the
/// submission with its summary, stores it and raises <see cref="Submitted"/>.
/// </summary>
/// <remarks>
/// A product adds its policy by deriving. <see cref="Validate"/> is where a further check rejects a submission,
/// <see cref="StoreFilesAsync"/> and <see cref="CreateSubmission"/> decide what is kept, and <see cref="OnSubmitted"/> or the event
/// is where a notification is sent.
/// </remarks>
public class FormProcessor {

	/// <summary>Raised after a submission was stored.</summary>
	public event EventHandlerEx<FormSubmission> Submitted;

	private readonly FormBinder _binder;
	private readonly FormValidator _validator;
	private readonly IFormDefinitionStore _definitions;
	private readonly IFormSubmissionStore _submissions;
	private readonly IFileStore<Guid> _files;

	/// <summary>Creates a processor.</summary>
	/// <param name="binder">Binds the submitted values to the definition.</param>
	/// <param name="validator">Checks the bound values.</param>
	/// <param name="definitions">Where the definitions are found by name.</param>
	/// <param name="submissions">Where accepted submissions are stored.</param>
	/// <param name="files">Where uploaded files are kept.</param>
	public FormProcessor(FormBinder binder, FormValidator validator, IFormDefinitionStore definitions, IFormSubmissionStore submissions, IFileStore<Guid> files) {
		Guard.ArgumentNotNull(binder, nameof(binder));
		Guard.ArgumentNotNull(validator, nameof(validator));
		Guard.ArgumentNotNull(definitions, nameof(definitions));
		Guard.ArgumentNotNull(submissions, nameof(submissions));
		Guard.ArgumentNotNull(files, nameof(files));
		_binder = binder;
		_validator = validator;
		_definitions = definitions;
		_submissions = submissions;
		_files = files;
	}

	/// <summary>Submits a form.</summary>
	/// <param name="request">The form's name, the values, the files and what the host knows about the submission.</param>
	/// <param name="cancellationToken">Cancels the fetching of data sources and the storing of files.</param>
	/// <returns>The stored submission, or the messages for the fields that failed.</returns>
	public async Task<FormSubmitResult> SubmitAsync(FormSubmitRequest request, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(request, nameof(request));

		// Find the definition the submission is for.
		var (found, definition) = await _definitions.TryGetAsync(request.FormName);
		if (!found)
			throw new InvalidOperationException($"There is no form named '{request.FormName}'");

		// Bind the submitted values with every source fetched, so that each choice can be checked against its options.
		var context = new FormBindContext { Values = request.Values, Tokens = request.Context, ResolveAllSources = true };
		var form = await _binder.BindAsync(definition, context, cancellationToken);

		// A new submission brings its files as uploads, so a value that names a file already in the store is not taken from it.
		form = FormTree.Rewrite(form, block => [block is FileField file ? file with { Value = null } : block]);

		// Reject a submission that fails validation, with the messages for its fields.
		var messages = Validate(form, request);
		if (messages.Length > 0)
			return new FormSubmitResult(messages);

		// Keep the files, then record and store the submission and tell the subscribers.
		var files = await StoreFilesAsync(form, request, cancellationToken);
		var submission = CreateSubmission(form, request, files);
		await _submissions.CreateAsync(submission);
		NotifySubmitted(submission);
		return new FormSubmitResult(submission);
	}

	/// <summary>Checks a bound submission. An override adds the product's own checks to the messages of the base.</summary>
	/// <param name="form">The bound form, whose fields hold the submitted values.</param>
	/// <param name="request">The submission as it arrived.</param>
	/// <returns>One message for each field that failed, or none to accept the submission.</returns>
	protected virtual FormFieldMessage[] Validate(Form form, FormSubmitRequest request) => _validator.Validate(form, request.Files).Value;

	/// <summary>
	/// Keeps each uploaded file in the file store and makes its key the value of its field. A signature is stored as the clean copy of its
	/// drawing (<see cref="SignatureBoxChecker.TryReadDrawing"/>), named <see cref="SignatureBox.FileName"/> with the media type
	/// <see cref="SignatureBox.ContentType"/> whatever the visitor's file was called, and keeps the moment the page posted as its value, as
	/// <see cref="SignatureBoxChecker.GetSignedUtc"/> takes it. A signature that is not a drawing is not kept.
	/// </summary>
	/// <param name="form">The bound form, whose file fields are kept.</param>
	/// <param name="request">The submission with its uploads.</param>
	/// <param name="cancellationToken">Cancels the copying.</param>
	/// <returns>A record of each file kept, whose key becomes the value of its field.</returns>
	protected virtual async Task<FormSubmissionFile[]> StoreFilesAsync(Form form, FormSubmitRequest request, CancellationToken cancellationToken) {
		// Only an upload for a file field of the form is kept. Each becomes a new file of the store.
		var kept = new List<FormSubmissionFile>();
		foreach (var field in form.GetAllFields().OfType<FileField>()) {
			var upload = request.Files.FirstOrDefault(candidate => candidate.FieldName == field.Id);
			if (upload == null)
				continue;
			if (field is SignatureBox) {
				if (!SignatureBoxChecker.TryReadDrawing(upload, out var drawing))
					continue;
				var drawingKey = _files.NewFile();
				await using (var target = _files.OpenWrite(drawingKey))
					await target.WriteAsync(drawing, cancellationToken);
				kept.Add(new FormSubmissionFile {
					Field = field.Id,
					Key = drawingKey,
					FileName = SignatureBox.FileName,
					ContentType = SignatureBox.ContentType,
					Length = drawing.Length,
					SignedUtc = SignatureBoxChecker.GetSignedUtc(request.Values.GetValueOrDefault(field.Id), DateTime.UtcNow, request.DrawnUtc)
				});
				continue;
			}
			var key = _files.NewFile();
			await using (var target = _files.OpenWrite(key))
				await upload.Content.CopyToAsync(target, cancellationToken);
			kept.Add(new FormSubmissionFile { Field = field.Id, Key = key, FileName = upload.FileName, ContentType = upload.ContentType, Length = upload.Length });
		}
		return kept.ToArray();
	}

	/// <summary>Records a validated submission from the bound form.</summary>
	/// <param name="form">The bound form, whose fields hold the accepted values.</param>
	/// <param name="request">The submission as it arrived.</param>
	/// <param name="files">The files kept for it.</param>
	protected virtual FormSubmission CreateSubmission(Form form, FormSubmitRequest request, FormSubmissionFile[] files) {
		// The values are those of the form's own fields, so nothing the form does not ask for is stored.
		var values = new FormValues();
		foreach (var field in form.GetAllFields().Where(field => field.Value != null))
			values[field.Id] = field.Value;
		foreach (var file in files)
			values[file.Field] = file.Key.ToString();

		// The summary quotes the values as they are, and a value is never read again for tokens. Only the form's values are its tokens.
		var summary = string.IsNullOrEmpty(form.Summary)
			? null
			: new StringFormatter(new ActionTokenResolver(token => values.TryGetValue(token, out var value) ? value : null)).Format(form.Summary);
		return new FormSubmission {
			ID = Guid.NewGuid(),
			FormName = form.Name,
			FormVersion = form.Version,
			SubmittedUtc = DateTime.UtcNow,
			Values = values,
			Files = files,
			Context = new Dictionary<string, string>(request.Context),
			Summary = summary
		};
	}

	/// <summary>Runs before <see cref="Submitted"/> is raised.</summary>
	/// <param name="submission">The stored submission.</param>
	protected virtual void OnSubmitted(FormSubmission submission) {
	}

	/// <summary>Tells the subclass and then the subscribers that a submission was stored.</summary>
	/// <param name="submission">The stored submission.</param>
	protected void NotifySubmitted(FormSubmission submission) {
		OnSubmitted(submission);
		Submitted?.Invoke(submission);
	}
}
