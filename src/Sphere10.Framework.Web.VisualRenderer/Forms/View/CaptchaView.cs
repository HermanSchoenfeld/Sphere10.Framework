// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// A captcha ready to draw: the <see cref="CaptchaBlock"/> of a form with the captcha its host supplies. It stands among the fields where
/// the author wrote it, or is the <see cref="FormView.SubmitCaptcha"/> that stands in the row of the submit button. With neither a site key
/// nor a frame it draws nothing.
/// </summary>
public sealed record CaptchaView : Block {

	/// <summary>The site key of the captcha the page shows itself, or null.</summary>
	public string SiteKey { get; init; }

	/// <summary>
	/// The address of a page of the receiver that shows the captcha in a frame and tells the form its token, or null for a captcha the page
	/// shows itself. When it is given, the frame is used and the site key is not.
	/// </summary>
	public string FrameUrl { get; init; }

	/// <summary>Whether the host supplied a captcha to draw.</summary>
	public bool IsShown => !string.IsNullOrWhiteSpace(SiteKey) || !string.IsNullOrWhiteSpace(FrameUrl);
}
