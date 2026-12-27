// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Data.Forms;

/// <summary>What a visitor sends to submit a form.</summary>
public class FormSubmitRequest {

	/// <summary>The name of the form's definition in the definition store.</summary>
	public string FormName { get; set; }

	/// <summary>The values by field identifier. A value for a field the form does not have is ignored.</summary>
	public FormValues Values { get; set => field = value ?? new FormValues(); } = new();

	/// <summary>The uploaded files, each for one file field.</summary>
	public FormFileUpload[] Files { get; set => field = value ?? Array.Empty<FormFileUpload>(); } = Array.Empty<FormFileUpload>();

	/// <summary>
	/// What the host knows about the submission, such as the page address. The values replace tokens of default values and are
	/// stored with the submission.
	/// </summary>
	public Dictionary<string, string> Context { get; set => field = value ?? new Dictionary<string, string>(); } = new();

	/// <summary>
	/// When the page that was submitted was drawn, in universal time, when the host knows it. A signature's moment is never earlier
	/// (<see cref="SignatureBoxChecker.GetSignedUtc"/>).
	/// </summary>
	public DateTime? DrawnUtc { get; set; }
}
