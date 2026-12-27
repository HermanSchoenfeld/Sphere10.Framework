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
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>What an <see cref="IFormFillReceiver"/> answers to a form that was sent: accepted, or refused with messages.</summary>
/// <param name="IsAccepted">Whether the form was taken. The page then shows <paramref name="Message"/> in place of the form.</param>
/// <param name="Message">
/// For an accepted form, what the page says in place of the form, or null for the form's own words. For a refused one, a message that
/// concerns the whole form, or null.
/// </param>
/// <param name="Errors">The messages of a refused form. One with a field is shown at that field, and one without concerns the whole form.</param>
public sealed record FormFillReply(bool IsAccepted, string Message, FormFieldMessage[] Errors) {

	/// <summary>The answer to a form that was taken.</summary>
	/// <param name="message">What the page says in place of the form, or null for the form's own words.</param>
	public static FormFillReply Accept(string message = null) => new(true, message, Array.Empty<FormFieldMessage>());

	/// <summary>The answer to a form that was not taken.</summary>
	/// <param name="errors">The messages, each at its field or, without a field, about the whole form.</param>
	/// <param name="message">A message about the whole form, or null.</param>
	public static FormFillReply Refuse(IEnumerable<FormFieldMessage> errors, string message = null)
		=> new(false, message, errors?.Where(error => error != null).ToArray() ?? Array.Empty<FormFieldMessage>());

	/// <summary>The answer that says what a <see cref="FormProcessor"/> decided.</summary>
	/// <param name="result">What the processor returned.</param>
	/// <param name="acceptedMessage">What the page says in place of an accepted form, or null for the form's own words.</param>
	public static FormFillReply From(FormSubmitResult result, string acceptedMessage = null) {
		Guard.ArgumentNotNull(result, nameof(result));
		return result.IsAccepted ? Accept(acceptedMessage) : Refuse(result.Messages);
	}
}
