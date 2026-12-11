// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The order of search results.</summary>
public class SearchSort {

	/// <summary>Orders by how well a result matches the text, which is the default.</summary>
	public const string Relevance = "relevance";

	/// <summary>Orders by when a result was last edited.</summary>
	public const string LastEdited = "lastEdited";

	/// <summary>Orders by when a result was created.</summary>
	public const string Created = "created";

	/// <summary>What to order by: <see cref="Relevance"/>, <see cref="LastEdited"/> or <see cref="Created"/>.</summary>
	[JsonProperty("field")]
	public string Field { get; set; } = Relevance;

	/// <summary>The direction for the time orders, <c>desc</c> for newest first or <c>asc</c>. Not sent for relevance.</summary>
	[JsonProperty("direction", NullValueHandling = NullValueHandling.Ignore)]
	public string Direction { get; set; }
}
