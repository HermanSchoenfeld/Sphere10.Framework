// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// Takes a form a person filled in and sent from a <see cref="FormFillView"/>. A product implements it over its own storage: it checks
/// what was sent, as a <see cref="FormProcessor"/> does, keeps it, and says whether the form was accepted.
/// </summary>
/// <remarks>
/// The view asks the receiver on a thread-pool thread. What it is given is what a person typed and drew, checked so far only by the
/// page, so the receiver checks it again before it keeps anything.
/// </remarks>
public interface IFormFillReceiver {

	/// <summary>Takes one sending of the form.</summary>
	/// <param name="request">
	/// The name of the form, the values by field identifier, the files (a signature is the file of its field, and the field's value the
	/// moment the page says it was signed) and the moment the form was drawn. The files are read before the task completes: their
	/// streams are over the bytes of the post, which the view lets go of afterwards.
	/// </param>
	/// <param name="cancellationToken">Ends the wait when the view is going away.</param>
	/// <returns>That the form is accepted, or the messages that refuse it, which the page shows at their fields.</returns>
	Task<FormFillReply> SubmitAsync(FormSubmitRequest request, CancellationToken cancellationToken);
}
