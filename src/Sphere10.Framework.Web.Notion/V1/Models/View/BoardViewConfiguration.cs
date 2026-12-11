// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The configuration of a board view.</summary>
public class BoardViewConfiguration : ViewConfiguration {

	/// <inheritdoc />
	public override string Type => ViewType.BoardValue;

	/// <summary>The property whose values are the columns of the board.</summary>
	[JsonProperty("group_by")]
	public ViewGroupBy GroupBy { get; set; }

	/// <summary>The property whose values divide the board into rows, or null for a board without rows.</summary>
	[JsonProperty("sub_group_by")]
	public ViewGroupBy SubGroupBy { get; set; }

	/// <summary>The properties shown on each card, in order. Null when the view has none of its own.</summary>
	[JsonProperty("properties")]
	public ViewPropertyConfiguration[] Properties { get; set; }

	/// <summary>Where the image of each card comes from, or null for cards without one.</summary>
	[JsonProperty("cover")]
	public ViewCover Cover { get; set; }

	/// <summary>The size of the image: <c>small</c>, <c>medium</c> or <c>large</c>.</summary>
	[JsonProperty("cover_size")]
	public string CoverSize { get; set; }

	/// <summary>How the image fits the card: <c>contain</c> shows all of it and <c>cover</c> fills the card.</summary>
	[JsonProperty("cover_aspect")]
	public string CoverAspect { get; set; }

	/// <summary>How the properties of a card are laid out: <c>list</c> or <c>compact</c>.</summary>
	[JsonProperty("card_layout")]
	public string CardLayout { get; set; }
}
