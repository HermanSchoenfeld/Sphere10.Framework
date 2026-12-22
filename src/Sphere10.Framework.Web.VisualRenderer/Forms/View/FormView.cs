// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// A form ready to draw. It is one bound form, with its sources fetched, its repeaters expanded, its display policies applied, its
/// values filled in and every message resolved, so drawing it needs no callback. Its children are its sections, and any other visual
/// node may stand among them. <see cref="FormVisualBuilder"/> builds it from a form that <see cref="FormBinder"/> bound.
/// </summary>
public sealed record FormBlock : ContainerVisual {
	/// <summary>The name the form is stored and submitted under.</summary>
	public string Name { get; init; } = "";

	/// <summary>The version of the definition, which the page posts with the values.</summary>
	public string Version { get; init; }

	/// <summary>The hash of the definition the page was drawn from, which the page posts with the values.</summary>
	public string Hash { get; init; }

	/// <summary>The heading of the form.</summary>
	public string Title { get; init; }

	/// <summary>Text under the heading.</summary>
	public string Description { get; init; }

	/// <summary>Whether the form is drawn to be filled in or edited, or as the answers of a submission.</summary>
	public FormMode Mode { get; init; }

	/// <summary>The address the form posts to, or null for a form that is drawn but cannot be sent from the page.</summary>
	public string Action { get; init; }

	/// <summary>The text of the submit button.</summary>
	public string SubmitText { get; init; } = "Submit";

	/// <summary>The message that replaces the form once a submission is accepted.</summary>
	public string SubmittedMessage { get; init; } = "";

	/// <summary>The address the page moves to once a submission is accepted, in place of showing <see cref="SubmittedMessage"/>.</summary>
	public string Redirect { get; init; }

	/// <summary>Heads the summary of the fields that need attention after a submission failed.</summary>
	public string NeedsAttentionMessage { get; init; } = "";

	/// <summary>Shown above the submit button when a submission does not reach its receiver.</summary>
	public string SubmitFailedMessage { get; init; } = "";

	/// <summary>Whether the visitor's browser keeps a half-filled form for a later visit.</summary>
	public bool KeepDraft { get; init; }

	/// <summary>The site key of the captcha the form shows before it is sent, or null for a form without one.</summary>
	public string CaptchaSiteKey { get; init; }

	/// <summary>
	/// The address of a page of the receiver that shows the captcha in a frame and tells the form its token, or null for a form that
	/// shows the captcha itself. When it is given, the frame is used and the site key is not.
	/// </summary>
	public string CaptchaFrameUrl { get; init; }

	/// <summary>A text of the receiver's own that the page posts back unchanged with the values, or null for none.</summary>
	public string ReceiverState { get; init; }

	/// <summary>Messages of a failed submission that concern no single field, drawn above the submit button.</summary>
	public string[] Errors { get; init; } = Array.Empty<string>();
}
