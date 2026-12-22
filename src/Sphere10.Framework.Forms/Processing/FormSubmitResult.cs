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

/// <summary>The outcome of submitting a form, which is the stored submission or the messages for the fields that failed.</summary>
public class FormSubmitResult {

	/// <summary>Creates the outcome of an accepted submission.</summary>
	/// <param name="submission">The stored submission.</param>
	public FormSubmitResult(FormSubmission submission) {
		Guard.ArgumentNotNull(submission, nameof(submission));
		Submission = submission;
		Messages = Array.Empty<FormFieldMessage>();
	}

	/// <summary>Creates the outcome of a rejected submission.</summary>
	/// <param name="messages">One message for each field that failed.</param>
	public FormSubmitResult(FormFieldMessage[] messages) {
		Guard.ArgumentNotNull(messages, nameof(messages));
		Messages = messages;
	}

	/// <summary>The stored submission, or null when the submission was rejected.</summary>
	public FormSubmission Submission { get; }

	/// <summary>One message for each field that failed, which is empty for an accepted submission.</summary>
	public FormFieldMessage[] Messages { get; }

	/// <summary>Whether the submission was accepted and stored.</summary>
	public bool IsAccepted => Submission != null;
}
