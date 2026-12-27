// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data.Forms;
using System;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>What every field of a form shares. A field is submitted under its <see cref="Name"/> with its value as text.</summary>
public abstract record FieldView : Block {
	/// <summary>The identifier the field is submitted and stored under.</summary>
	public string Name { get; init; } = "";

	/// <summary>The label drawn with the field, which its messages name it by.</summary>
	public string Label { get; init; } = "";

	/// <summary>Text drawn under the field to help the visitor.</summary>
	public string Help { get; init; }

	/// <summary>Text shown inside an empty field.</summary>
	public string Placeholder { get; init; }

	/// <summary>Whether the field must have a value.</summary>
	public bool Required { get; init; }

	/// <summary>The message shown when a required field has no value.</summary>
	public string RequiredMessage { get; init; }

	/// <summary>The message shown when the value is not one the kind of field accepts, such as an email address that is not one.</summary>
	public string InvalidMessage { get; init; }

	/// <summary>The value as text, in the format the forms core submits it.</summary>
	public string Value { get; init; }

	/// <summary>The rules the value must meet, in the order they are checked.</summary>
	public FormRuleData[] Rules { get; init; } = Array.Empty<FormRuleData>();

	/// <summary>The message of a failed submission that concerns this field, or null.</summary>
	public string Error { get; init; }
}
