// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>What the host tells <see cref="FormPreparer"/> about the page a form is drawn in and the receiver it posts to.</summary>
public sealed record FormViewOptions {
	/// <summary>The address the form posts to, or null for a form that is drawn but cannot be sent from the page.</summary>
	public string Action { get; init; }

	/// <summary>
	/// The address of the receiver's options of a named source, with a <c>{Name}</c> token for the source's name, such as
	/// <c>https://forms.example.com/api/forms/v1/contact/sources/{Name}</c>. A <c>host</c> source that the page fetches for itself is
	/// fetched from there. Null leaves such a source with the options the page was drawn with.
	/// </summary>
	public string SourceUrl { get; init; }

	/// <summary>The address of a stored file, with a <c>{Value}</c> token for its key, which a form drawn as answers links to. Null draws no link.</summary>
	public string FileUrl { get; init; }

	/// <summary>The files of the submission a form drawn as answers shows, which name the files its fields hold.</summary>
	public FormSubmissionFile[] Files { get; init; } = Array.Empty<FormSubmissionFile>();

	/// <summary>
	/// The zone of the reader, in which a form drawn as answers states when a signature was signed, such as
	/// <c>Signed 24 Dec 2026 15:30:12 UTC+10:00</c>. Null states it in UTC, which a server that does not know its reader's zone does. A
	/// desktop application gives <see cref="TimeZoneInfo.Local"/>.
	/// </summary>
	public TimeZoneInfo TimeZone { get; init; }

	/// <summary>The messages of a failed submission. A message without a field concerns the whole form.</summary>
	public FormFieldMessage[] Errors { get; init; } = Array.Empty<FormFieldMessage>();

	/// <summary>The hash of the definition the form was bound from, which <see cref="FormPreparer.Prepare"/> sets itself.</summary>
	public string Hash { get; init; }

	/// <summary>
	/// The site key of the captcha that the form's <see cref="CaptchaBlock"/> shows before it is sent, or null for none. A form without the
	/// block shows no captcha, whatever the host gives here.
	/// </summary>
	public string CaptchaSiteKey { get; init; }

	/// <summary>
	/// The address of a page of the receiver that shows the captcha, for a form drawn in the pages of other sites. A captcha's site key
	/// works only on the host names it was issued for, so such a form cannot show the captcha itself. It shows this page in a frame
	/// instead, and the page tells the form the captcha's token. Null shows the captcha in the page itself, from
	/// <see cref="CaptchaSiteKey"/>. When both are given, the frame is used.
	/// </summary>
	public string CaptchaFrameUrl { get; init; }

	/// <summary>
	/// A text of the receiver's own that the page posts back unchanged with the values, or null for none. A receiver that keeps nothing
	/// between drawing a form and reading its answers puts here what it has to know again. Every visitor can read and change the text, so
	/// the receiver seals it, for which <see cref="ItemSealer{TItem}"/> is made.
	/// </summary>
	public string ReceiverState { get; init; }
}
