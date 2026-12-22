// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A run of text in one style, as <see cref="InlineRuns"/> gives it.</summary>
/// <param name="Text">The text.</param>
/// <param name="Bold">Whether it is bold.</param>
/// <param name="Italic">Whether it is italic.</param>
/// <param name="Underline">Whether it is underlined.</param>
/// <param name="Strikethrough">Whether it is struck through.</param>
/// <param name="Code">Whether it is set as code.</param>
/// <param name="Color">Its colour.</param>
/// <param name="Url">The address it links to, or null when it is no link.</param>
public readonly record struct TextRun(
	string Text = "",
	bool Bold = false,
	bool Italic = false,
	bool Underline = false,
	bool Strikethrough = false,
	bool Code = false,
	Color Color = Color.Default,
	string Url = null
);
