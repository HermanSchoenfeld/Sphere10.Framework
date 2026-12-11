// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>An inline equation in rich text sent to Notion.</summary>
public class RichTextEquationInput : RichTextBaseInput {

	/// <summary>The kind of rich text, always an equation.</summary>
	public override RichTextType Type => RichTextType.Equation;

	/// <summary>The equation.</summary>
	[JsonProperty("equation")]
	public Equation Equation { get; set; }
}
