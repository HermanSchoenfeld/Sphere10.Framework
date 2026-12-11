// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// A run of text with its formatting, the unit all text of the private API is made of. Notion writes it as <c>["text"]</c> or
/// <c>["text", [["b"], ["a", "https://..."]]]</c>. A mention has the text <c>‣</c> and a format that names what it points to.
/// </summary>
[JsonConverter(typeof(DecorationConverter))]
public class Decoration {

	/// <summary>The text of a run that stands for a mention of a page, user or date.</summary>
	public const string MentionText = "‣";

	/// <summary>The text of a run that stands for an inline equation.</summary>
	public const string EquationText = "⁍";

	/// <summary>Creates an empty run for the serializer.</summary>
	public Decoration() {
	}

	/// <summary>Creates a run of text.</summary>
	/// <param name="text">The text.</param>
	/// <param name="formats">The formatting applied to all of it.</param>
	public Decoration(string text, params DecorationFormat[] formats) {
		Text = text;
		Formats = formats;
	}

	/// <summary>The text of the run.</summary>
	public string Text { get; set; }

	/// <summary>The formatting applied to the whole run, which is empty for plain text.</summary>
	public DecorationFormat[] Formats { get; set; } = [];

	/// <summary>Whether the run stands for something other than its text: a mention or an inline equation.</summary>
	public bool IsPlaceholder => Text is MentionText or EquationText;

	/// <summary>The format of a kind, or null when the run does not have it.</summary>
	/// <param name="type">One of the <see cref="DecorationType"/> values.</param>
	public DecorationFormat FindFormat(string type)
		=> Formats.FirstOrDefault(format => string.Equals(format.Type, type, StringComparison.Ordinal));
}
