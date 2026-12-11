// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The configuration of a form view.</summary>
public class FormViewConfiguration : ViewConfiguration {

	/// <inheritdoc />
	public override string Type => ViewType.FormValue;

	/// <summary>Whether the form no longer takes answers.</summary>
	[JsonProperty("is_form_closed")]
	public bool? IsFormClosed { get; set; }

	/// <summary>Whether someone who is not signed in may answer.</summary>
	[JsonProperty("anonymous_submissions")]
	public bool? AnonymousSubmissions { get; set; }

	/// <summary>
	/// What someone who answered may do with the page of the answer: <c>none</c>, <c>comment_only</c>, <c>reader</c>,
	/// <c>read_and_write</c> or <c>editor</c>.
	/// </summary>
	[JsonProperty("submission_permissions")]
	public string SubmissionPermissions { get; set; }
}
