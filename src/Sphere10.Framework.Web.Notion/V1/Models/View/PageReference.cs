// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>A page named by its ID alone, as the results of a view query list the pages a view shows.</summary>
public class PageReference {

	/// <summary>The kind of object, which is <c>page</c>.</summary>
	[JsonProperty("object")]
	public string Object { get; set; }

	/// <summary>The ID of the page.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }
}
