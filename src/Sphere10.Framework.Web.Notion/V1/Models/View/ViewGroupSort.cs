// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The order of the groups of a view.</summary>
public class ViewGroupSort {

	/// <summary>The order: <c>manual</c>, <c>ascending</c> or <c>descending</c>.</summary>
	[JsonProperty("type")]
	public string Type { get; set; }
}
