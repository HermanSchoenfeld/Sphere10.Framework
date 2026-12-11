// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Names a view and holds the changes to make to it. The request is sent as the body without the ID, and a member that is null is
/// left out and so stays as it is in Notion.
/// </summary>
public class UpdateViewRequest {

	/// <summary>The ID of the view to change. It travels in the address, not in the body.</summary>
	[JsonIgnore]
	public string ViewId { get; set; }

	/// <summary>The new name, or null to keep the name.</summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>The new filter, as an object that is written to JSON as it is, or null to keep the filter.</summary>
	[JsonProperty("filter")]
	public object Filter { get; set; }

	/// <summary>The new sorts, the first one deciding first, or null to keep the sorts.</summary>
	[JsonProperty("sorts")]
	public IEnumerable<UpdateViewSort> Sorts { get; set; }

	/// <summary>The new settings of the view's layout, or null to keep them.</summary>
	[JsonProperty("configuration")]
	public ViewConfiguration Configuration { get; set; }
}
