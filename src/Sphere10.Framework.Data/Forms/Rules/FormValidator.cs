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

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// Checks the values of a bound form on the server. Each field yields at most one message, from the first check that fails, in the
/// order a page applies them, which is <c>required</c>, then what the kind of field implies, then the field's rules. A signature that
/// arrives is checked last to be a drawing, once its rules have limited its size.
/// </summary>
/// <remarks>
/// It reads the values and the rules from the fields of the form that <see cref="FormBinder"/> returned, which is where the shared
/// validation rules a field names have been copied into the field. A page's own validation is a convenience. This is the decision.
/// </remarks>
public class FormValidator {
	private readonly FormMessages _messages;
	private readonly IServiceProvider _services;

	/// <summary>Creates a validator.</summary>
	/// <param name="messages">The message texts, or null for the defaults.</param>
	/// <param name="services">The host's services, through which a custom rule finds its evaluator, or null for none.</param>
	public FormValidator(FormMessages messages = null, IServiceProvider services = null) {
		_messages = messages ?? new FormMessages();
		_services = services;
	}

	/// <summary>Checks every field of a bound form.</summary>
	/// <param name="form">The bound form, whose fields hold the submitted values.</param>
	/// <param name="uploads">The files that arrive with the submission, which file rules are checked against, or null for none.</param>
	/// <returns>A result that fails when any field does, whose value holds one message for each failing field.</returns>
	public Result<FormFieldMessage[]> Validate(Form form, IEnumerable<FormFileUpload> uploads = null) {
		Guard.ArgumentNotNull(form, nameof(form));
		var files = uploads?.ToArray() ?? Array.Empty<FormFileUpload>();
		var failures = new List<FormFieldMessage>();

		// Check each field on its own, and report the first thing wrong with it.
		foreach (var field in form.GetAllFields()) {
			var context = new FormRuleContext(form, field, _messages, _services, files.FirstOrDefault(upload => upload.FieldName == field.Id));
			var value = context.Value;

			// A file that arrives with the submission is the field's value to be, and an unticked check box has none.
			var hasUpload = context.Upload != null;
			var isEmpty = !hasUpload && (string.IsNullOrWhiteSpace(value) || field is CheckBox && value == CheckBox.FalseValue);
			string message;
			if (isEmpty && field.Required)
				message = _messages.Resolve(field.RequiredMessage ?? _messages.Required, field);
			else if (!isEmpty && !hasUpload && !FieldCheckers.For(field).IsWellFormed(field, value))
				message = _messages.Resolve(field.InvalidMessage ?? FieldCheckers.For(field).GetInvalidMessage(field, _messages) ?? _messages.Invalid, field);
			else
				message = (field.Rules ?? []).FirstOrDefault(rule => (!isEmpty || RuleCheckers.For(rule).AppliesToEmpty) && !RuleCheckers.For(rule).IsSatisfiedBy(rule, context)) is { } failed
					? RuleCheckers.GetMessage(failed, context)
					: null;
			if (message == null && hasUpload && field is SignatureBox && !SignatureBoxChecker.IsDrawing(context.Upload))
				message = _messages.Resolve(field.InvalidMessage ?? _messages.InvalidSignature, field);
			if (message != null)
				failures.Add(new FormFieldMessage(field.Id, message));
		}

		// The result fails with the same messages it carries per field.
		var result = Result<FormFieldMessage[]>.From(failures.ToArray());
		foreach (var failure in failures)
			result.AddError(failure.Message);
		return result;
	}
}
