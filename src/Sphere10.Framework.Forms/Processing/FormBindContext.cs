// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>What a definition is bound with, which is the values of a submission, the purpose of the form and the host's tokens.</summary>
public class FormBindContext {

	/// <summary>The values to fill in, by field identifier. A field without one keeps the default value of its definition.</summary>
	public FormValues Values { get; set => field = value ?? new FormValues(); } = new();

	/// <summary>What the bound form is for, which decides how the display policies apply.</summary>
	public FormMode Mode { get; set; }

	/// <summary>The values of the tokens a default value may use, such as <c>{PageUrl}</c>. A token without one stays as it is written.</summary>
	public Dictionary<string, string> Tokens { get; set => field = value ?? new Dictionary<string, string>(); } = new();

	/// <summary>
	/// Whether the binder also fetches the sources a page fetches for itself. A processor sets it, so that every choice of a
	/// submission can be checked against its options.
	/// </summary>
	public bool ResolveAllSources { get; set; }
}
