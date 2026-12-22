// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Flattens text, whose styles nest as elements, into runs of one style each, which is how the renderers draw it. A string becomes a
/// <see cref="TextRun"/> with the styles of the elements around it, a <see cref="Break"/> a run of one line break, and an inline element
/// that holds no text, such as a <see cref="Reference"/>, stays itself.
/// </summary>
public static class InlineRuns {

	/// <summary>The deepest nesting of styles that text may have.</summary>
	public const int MaxDepth = 64;

	/// <summary>Returns the runs of some text, in order.</summary>
	/// <param name="content">The text: strings and <see cref="Inline"/> elements.</param>
	/// <returns><see cref="TextRun"/> values and <see cref="Inline"/> elements that hold no text.</returns>
	public static IEnumerable<object> Flatten(IEnumerable<object> content) {
		var runs = new List<object>();
		if (content != null)
			Flatten(content, new TextRun(), runs, 0);
		return runs;
	}

	private static void Flatten(IEnumerable<object> content, TextRun style, List<object> runs, int depth) {
		if (depth > MaxDepth)
			throw new InvalidOperationException($"Text nests its styles deeper than {MaxDepth} levels.");
		foreach (var item in content)
			switch (item) {
				case null:
					break;
				case string text:
					runs.Add(style with { Text = text });
					break;
				case Break:
					runs.Add(style with { Text = "\n" });
					break;
				case InlineContainer container:
					Flatten(container.Content, Apply(style, container), runs, depth + 1);
					break;
				case Inline inline:
					runs.Add(inline);
					break;
				default:
					throw new InvalidOperationException($"Text cannot hold a {item.GetType().Name}.");
			}
	}

	private static TextRun Apply(TextRun style, InlineContainer container)
		=> container switch {
			Bold => style with { Bold = true },
			Italic => style with { Italic = true },
			Underline => style with { Underline = true },
			Strikethrough => style with { Strikethrough = true },
			Code => style with { Code = true },
			Highlight highlight => style with { Color = highlight.Color },
			Link link => style with { Url = link.Url ?? string.Empty },
			_ => style
		};
}
