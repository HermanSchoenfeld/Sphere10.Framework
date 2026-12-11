// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// The properties of a block: each a name with the runs of text that are its value. A text block has <c>title</c>, media has
/// <c>source</c> and <c>caption</c>, and the row of a database has one entry per column, keyed by the column's ID in the schema.
/// </summary>
[JsonConverter(typeof(PropertyMapConverter))]
public class PropertyMap : Dictionary<string, Decoration[]> {

	/// <summary>The property that holds the text of a block and the title of a page.</summary>
	public const string Title = "title";

	/// <summary>The property that holds the address of a media block's file.</summary>
	public const string Source = "source";

	/// <summary>The property that holds the caption of a media block.</summary>
	public const string Caption = "caption";

	/// <summary>The text of a property without its formatting, or the empty string when the block has no such property.</summary>
	/// <param name="name">The name of the property, or the ID of a database column.</param>
	public string GetText(string name)
		=> TryGetValue(name, out var decorations) ? ToPlainText(decorations) : string.Empty;

	/// <summary>The text of some runs without their formatting. Mentions and inline equations, which have no text of their own, are left out.</summary>
	/// <param name="decorations">The runs, or null for none.</param>
	public static string ToPlainText(IEnumerable<Decoration> decorations)
		=> decorations == null ? string.Empty
			: string.Concat(decorations.Where(decoration => decoration is { IsPlaceholder: false }).Select(decoration => decoration.Text));
}
