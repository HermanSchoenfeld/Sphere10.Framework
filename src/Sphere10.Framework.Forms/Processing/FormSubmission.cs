// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// One accepted submission of a form. It records the name and version of the definition it was made with, so that it still reads
/// true after the definition changes.
/// </summary>
public class FormSubmission {

	/// <summary>The submission's own identity.</summary>
	public Guid ID { get; set; }

	/// <summary>The name of the definition the submission was made with.</summary>
	public string FormName { get; set; }

	/// <summary>The version of the definition the submission was made with.</summary>
	public string FormVersion { get; set; }

	/// <summary>When the submission was accepted, in universal time.</summary>
	public DateTime SubmittedUtc { get; set; }

	/// <summary>The values by field identifier.</summary>
	public FormValues Values { get; set => field = value ?? new FormValues(); } = new();

	/// <summary>The files stored with the submission.</summary>
	public FormSubmissionFile[] Files { get; set => field = value ?? Array.Empty<FormSubmissionFile>(); } = Array.Empty<FormSubmissionFile>();

	/// <summary>What the host knew about the submission, such as the page address.</summary>
	public Dictionary<string, string> Context { get; set => field = value ?? new Dictionary<string, string>(); } = new();

	/// <summary>The definition's summary template with the submission's values, or null when the definition has none.</summary>
	public string Summary { get; set; }
}
