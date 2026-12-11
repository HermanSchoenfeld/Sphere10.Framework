// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>One piece of formatting of a <see cref="Decoration"/>: its kind and, for kinds that need one, a value.</summary>
public class DecorationFormat {

	/// <summary>Creates an empty format for the serializer.</summary>
	public DecorationFormat() {
	}

	/// <summary>Creates a format.</summary>
	/// <param name="type">One of the <see cref="DecorationType"/> values.</param>
	/// <param name="value">The value of the format, or null for a kind without one.</param>
	public DecorationFormat(string type, JToken value = null) {
		Type = type;
		Value = value;
	}

	/// <summary>The kind of formatting, one of the <see cref="DecorationType"/> values.</summary>
	public string Type { get; set; }

	/// <summary>
	/// The value of the format: the address of a link, the ID of a mentioned page or user, the name of a colour, the object of a date.
	/// Null for bold, italic and the other kinds that need none.
	/// </summary>
	public JToken Value { get; set; }

	/// <summary>The value as text, or null when the format has none or its value is not text.</summary>
	public string Text => Value?.Type == JTokenType.String ? (string)Value : null;
}
