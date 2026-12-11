// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The kinds of formatting a <see cref="DecorationFormat"/> can be, as the values of <see cref="DecorationFormat.Type"/>.</summary>
public static class DecorationType {

	/// <summary>Bold text.</summary>
	public const string Bold = "b";

	/// <summary>Italic text.</summary>
	public const string Italic = "i";

	/// <summary>Struck-through text.</summary>
	public const string Strike = "s";

	/// <summary>Inline code.</summary>
	public const string Code = "c";

	/// <summary>Underlined text.</summary>
	public const string Underline = "_";

	/// <summary>A link, whose value is its address.</summary>
	public const string Link = "a";

	/// <summary>A colour, whose value is its name.</summary>
	public const string Color = "h";

	/// <summary>A mention of a user, whose value is the user's ID.</summary>
	public const string User = "u";

	/// <summary>A mention of a page, whose value is the page's ID.</summary>
	public const string Page = "p";

	/// <summary>An inline equation, whose value is its LaTeX.</summary>
	public const string Equation = "e";

	/// <summary>A comment thread, whose value is the discussion's ID.</summary>
	public const string Discussion = "m";

	/// <summary>A mention of a date, whose value is a <see cref="FormattedDate"/>.</summary>
	public const string Date = "d";

	/// <summary>A link to a record of another workspace, whose value is the record's ID and its workspace's.</summary>
	public const string ExternalLink = "‣";

	/// <summary>An embedded object of another service, whose value is its ID.</summary>
	public const string ExternalObjectInstance = "eoi";

	/// <summary>A link shown as a mention, whose value describes the linked page.</summary>
	public const string LinkMention = "lm";

	/// <summary>A suggested edit, whose value is the suggestion's ID.</summary>
	public const string SuggestionEdit = "si";

	/// <summary>A custom emoji, whose value is the emoji's ID.</summary>
	public const string CustomEmoji = "ce";
}
