// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names the page that <see cref="IPagesClient.MoveAsync"/> moves and the parent it moves under.</summary>
public class MovePageRequest {

	/// <summary>The ID of the page to move. It is part of the address and stays out of the body.</summary>
	[JsonIgnore]
	public string PageId { get; set; }

	/// <summary>The page or data source that the page moves under.</summary>
	[JsonProperty("parent")]
	public MovePageParent Parent { get; set; }

	/// <summary>
	/// What happens, on a move into a data source, to a property of the page that the data source does not have: <c>add</c> adds it to
	/// the data source and <c>omit</c> drops it. Null leaves it to Notion, which adds.
	/// </summary>
	[JsonProperty("missing_properties")]
	public string MissingProperties { get; set; }
}
